using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Polly;
using Polly.Retry;
using SteamWebApiLib.Exceptions;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Models.AppDetails;
using SteamWebApiLib.Models.Featured;
using SteamWebApiLib.Models.FeaturedCategories;
using SteamWebApiLib.Models.PackageDetails;
using SteamWebApiLib.Models.BriefInfo;
using SteamWebApiLib.Models.News;
using SteamWebApiLib.Models.Reviews;

namespace SteamWebApiLib
{
    /// <summary>
    /// Sends requests to Steam and retries HTTP responses with a status of 500 or higher.
    /// The client adds no attempt after a transport error or cancellation.
    /// The limit is 100 seconds for the headers of each attempt and 100 more for the body.
    /// </summary>
    public sealed class SteamApiClient : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly HttpClient _catalogClient;

        internal HttpMessageHandler CatalogHandler { get; }

        private const string CatalogOrigin = "https://api.steampowered.com";
        // Steam documents 50000 as the largest page. The default of 10000 needs about four times more requests.
        private const string CatalogUrl = CatalogOrigin + "/IStoreService/GetAppList/v1/?max_results=50000&include_games=true";
        private const string AllCategories = "&include_dlc=true&include_software=true&include_videos=true&include_hardware=true";
        private const string GamesOnly = "&include_dlc=false&include_software=false&include_videos=false&include_hardware=false";

        private readonly SteamApiConfig _config;
        private readonly HttpMessageHandler _handler;

        // Not disposed, because a body read can still ask for its state.
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();

        private bool _disposedValue;


        /// <summary>
        /// Creates a reusable client for Steam requests.
        /// </summary>
        /// <param name="config">Client settings. Pass null to use the defaults.</param>
        public SteamApiClient(SteamApiConfig? config = null)
            : this(config, new HttpClientHandler(), CreateCatalogHandler())
        {
        }

        internal static HttpClientHandler CreateCatalogHandler()
        {
            // A redirect must never forward the catalog key to another host.
            return new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false };
        }

        /// <summary>
        /// Creates a client with independent transports for ordinary requests and the authenticated catalog.
        /// </summary>
        /// <param name="config">Endpoints, API key and retry settings.</param>
        /// <param name="handler">The transport for all requests except the catalog.</param>
        /// <param name="catalogHandler">A trusted transport that receives the catalog key.</param>
        /// <returns>A client that owns both handler chains. On failure the caller retains ownership.</returns>
        /// <remarks>
        /// Do not change or reuse either chain after construction. A custom catalog handler must
        /// preserve the destination, avoid redirects and cookies, and keep the key out of logs.
        /// The client checks redirects and cookies only in HttpClientHandler and SocketsHttpHandler.
        /// </remarks>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">The chains overlap, are incomplete or allow catalog redirects or cookies.</exception>
        public static SteamApiClient CreateWithHandlers(
            SteamApiConfig config,
            HttpMessageHandler handler,
            HttpMessageHandler catalogHandler
        )
        {
            ArgumentNullException.ThrowIfNull(config);
            ArgumentNullException.ThrowIfNull(handler);
            ArgumentNullException.ThrowIfNull(catalogHandler);
            return new SteamApiClient(config, handler, catalogHandler);
        }

        private static void ValidateHandlers(HttpMessageHandler handler, HttpMessageHandler catalogHandler)
        {
            var seen = new HashSet<HttpMessageHandler>(ReferenceEqualityComparer.Instance);

            HttpMessageHandler Visit(HttpMessageHandler current, string parameter)
            {
                while (seen.Add(current))
                {
                    if (current is not DelegatingHandler wrapper) return current;
                    current = wrapper.InnerHandler ?? throw new ArgumentException("Missing inner handler.", parameter);
                }

                throw new ArgumentException("Handler chains must be separate and acyclic.", parameter);
            }

            Visit(handler, nameof(handler));
            var transport = Visit(catalogHandler, nameof(catalogHandler));
            if (transport is HttpClientHandler { AllowAutoRedirect: true } or HttpClientHandler { UseCookies: true }
                or SocketsHttpHandler { AllowAutoRedirect: true } or SocketsHttpHandler { UseCookies: true })
            {
                throw new ArgumentException("Disable catalog redirects and cookies.", nameof(catalogHandler));
            }
        }

        internal SteamApiClient(SteamApiConfig? config, HttpMessageHandler handler)
            : this(config, handler, null)
        {
        }

        internal SteamApiClient(SteamApiConfig? config, HttpMessageHandler handler, HttpMessageHandler? catalogHandler)
        {
            if (catalogHandler != null) ValidateHandlers(handler, catalogHandler);
            _config = config ?? new SteamApiConfig();
            _handler = handler;
            _httpClient = new HttpClient(handler);
            CatalogHandler = catalogHandler ?? handler;
            _catalogClient = new HttpClient(CatalogHandler, disposeHandler: CatalogHandler != handler);
        }


        /// <summary>
        /// Reads the complete Steam Store catalog. If a page fails, the call returns no partial list.
        /// </summary>
        /// <remarks>Set <see cref="SteamApiConfig.ApiKey"/> and keep the default Web API address.</remarks>
        /// <param name="token">Cancels the request and any retry delay.</param>
        /// <returns>App IDs and names in catalog order.</returns>
        /// <exception cref="InvalidOperationException">The API key or Web API address is invalid.</exception>
        /// <exception cref="HttpRequestException">The transport failed or the final HTTP status was not 200.</exception>
        /// <exception cref="SteamApiBadRequestException">The page or its continuation cursor was invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request or the request timed out.</exception>
        public async Task<SteamAppBriefInfoList> GetAppListAsync(CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();
            var key = _config.ApiKey;
            if (key == null || key.Length != 32 || !key.All(Uri.IsHexDigit))
            {
                throw new InvalidOperationException(
                    "Set SteamApiConfig.ApiKey to a 32-digit hexadecimal Steam Web API key."
                );
            }

            if (!Uri.TryCreate(_config.SteamPoweredBaseUrl, UriKind.Absolute, out var origin) ||
                origin.AbsoluteUri != CatalogOrigin + "/")
            {
                throw new InvalidOperationException("The catalog requires " + CatalogOrigin + ".");
            }

            var pageUrl = CatalogUrl + (_config.CatalogGamesOnly ? GamesOnly : AllCategories);
            var apps = new List<SteamAppBriefInfo>();
            int cursor = 0;
            do
            {
                var url = pageUrl;
                if (cursor != 0)
                {
                    url += "&last_appid=" + cursor.ToString(CultureInfo.InvariantCulture);
                }

                using (var response = await SendAsync(_catalogClient, url, key, token).ConfigureAwait(false))
                {
                    token.ThrowIfCancellationRequested();
                    if (response.StatusCode != HttpStatusCode.OK)
                    {
                        throw new HttpRequestException(
                            $"The Steam catalog returned HTTP {(int)response.StatusCode}.",
                            inner: null,
                            statusCode: response.StatusCode
                        );
                    }

                    using (var reader = await OpenBodyAsync(_catalogClient, response, token).ConfigureAwait(false))
                    {
                        cursor = CatalogPageReader.Read(reader, apps, cursor, token);
                    }
                }
                token.ThrowIfCancellationRequested();
            }
            while (cursor != 0);

            return new SteamAppBriefInfoList { Apps = apps.ToArray() };
        }

        /// <summary>
        /// Reads one page of reviews. Pass the returned cursor to request the next page.
        /// </summary>
        /// <param name="request">App ID, review filters and page selection.</param>
        /// <param name="token">Cancels the request and any retry delay.</param>
        /// <returns>A page of reviews. An empty list is valid.</returns>
        /// <exception cref="NotSupportedException">The request has a start offset but no cursor.</exception>
        /// <exception cref="SteamApiBadRequestException">Steam returned no review page, for example for an unknown app.</exception>
        public async Task<ReviewsResponse> GetReviewsAsync(GetReviewsRequest request,
            CancellationToken token = default)
        {
            var queryParameters = new QueryParametersBuilder();
            queryParameters.AppendParameter("input_json", CreateReviewsInput(request));

            var url = _config.SteamPoweredBaseUrl + "/IUserReviewsService/GetAppReviews/v1/" + queryParameters;
            var page = await GetAsync(url, reader => ResponseReader.ReadField<ReviewsResponse>(reader, "response"), token).ConfigureAwait(false);
            var count = page?.QuerySummary?.NumReviews;
            if (page == null || (page.Reviews == null && count != 0) || (page.Reviews is { Count: 0 } && count > 0))
            {
                throw new SteamApiBadRequestException("Steam did not return a page of reviews.");
            }

            // Steam omits the list on the page after the last review.
            page.Reviews ??= new List<Review>();
            if (count == ResponseContractResolver.MissingCount) page.QuerySummary!.NumReviews = 0;
            return page;
        }

        private static string CreateReviewsInput(GetReviewsRequest request)
        {
            var input = new JObject
            {
                ["appid"] = request.AppId,
                // The values of both enums match the Steam codes.
                ["filter"] = (int)request.Filter,
                ["review_type"] = (int)request.ReviewType,
                ["purchase_type"] = request.PurchaseType switch
                {
                    ReviewPurchaseType.SteamPurchase => 0,
                    ReviewPurchaseType.NonSteamPurchase => 2,
                    _ => 1,
                },
            };
            if (!string.IsNullOrWhiteSpace(request.Language)) input["languages"] = new JArray(request.Language);
            if (request.DayRange.HasValue) input["day_range"] = request.DayRange.Value;
            if (request.ReviewsPerPage.HasValue) input["num_per_page"] = request.ReviewsPerPage.Value;
            if (request.IncludeOffTopicActivity) input["filter_offtopic_activity"] = false;
            if (request.CreatedFrom.HasValue || request.CreatedTo.HasValue)
            {
                // Steam ignores a range if one side is missing or zero.
                input["date_range_start"] = ToSteamTime(request.CreatedFrom ?? DateTimeOffset.MinValue, roundUp: true);
                input["date_range_end"] = ToSteamTime(request.CreatedTo ?? DateTimeOffset.MaxValue, roundUp: false);
            }
            if (!string.IsNullOrWhiteSpace(request.Cursor))
            {
                input["cursor"] = request.Cursor;
            }
            else if (request.StartOffset is not (null or 0))
            {
                throw new NotSupportedException("Steam no longer supports a start offset. Use a cursor.");
            }
            return input.ToString(Formatting.None);
        }

        private static long ToSteamTime(DateTimeOffset time, bool roundUp)
        {
            var seconds = time.ToUnixTimeSeconds();
            if (roundUp && time.Ticks % TimeSpan.TicksPerSecond != 0) seconds++;
            return Math.Clamp(seconds, 1, uint.MaxValue);
        }

        /// <summary>
        /// Reads news for the requested app.
        /// </summary>
        /// <param name="request">App ID and news filters.</param>
        /// <param name="token">Cancels the request and any retry delay.</param>
        public async Task<SteamAppNews> GetAppNewsAsync(GetNewsRequest request,
            CancellationToken token = default)
        {
            var queryParameters = new QueryParametersBuilder();
            queryParameters.AppendParameter("format", "json");
            var appId = request.AppId;
            queryParameters.AppendParameter("appid", appId.ToString(CultureInfo.InvariantCulture));
            if (request.MaxLength.HasValue)
            {
                queryParameters.AppendParameter("maxlength", request.MaxLength.Value.ToString(CultureInfo.InvariantCulture));
            }
            if (request.EndDate.HasValue)
            {
                queryParameters.AppendParameter(
                    "enddate", request.EndDate.Value.ToUnixTimeSeconds().ToString()
                );
            }
            if (request.Count.HasValue)
            {
                queryParameters.AppendParameter("count", request.Count.Value.ToString());
            }

            var url = _config.SteamPoweredBaseUrl + "/ISteamNews/GetNewsForApp/v0002/" + queryParameters;
            var news = await GetAsync(url, reader => ResponseReader.ReadField<SteamAppNews>(reader, "appnews"), token).ConfigureAwait(false);
            if (news?.AppId != appId || news.NewsItems == null)
            {
                throw new SteamApiBadRequestException("Steam returned an invalid news response.");
            }
            return news;
        }

        /// <summary>
        /// Reads app details.
        /// </summary>
        /// <param name="appId">Steam app ID.</param>
        /// <param name="token">Cancels the request and any retry delay.</param>
        /// <returns>Store details. A missing price does not mean the app is free.</returns>
        public Task<SteamApp> GetSteamAppAsync(int appId, CancellationToken token = default)
        {
            return GetSteamAppAsync(appId, CountryCode.Unknown, Language.Unknown, token);
        }

        /// <summary>
        /// Reads app details for a store region.
        /// </summary>
        /// <param name="appId">Steam app ID.</param>
        /// <param name="countryCode">Store region for prices and currency. Use <see cref="CountryCode.Unknown"/> to omit it.</param>
        /// <param name="token">Cancels the request and any retry delay.</param>
        /// <returns>Store details. A missing price does not mean the app is free.</returns>
        public Task<SteamApp> GetSteamAppAsync(int appId, CountryCode countryCode,
            CancellationToken token = default)
        {
            return GetSteamAppAsync(appId, countryCode, Language.Unknown, token);
        }

        /// <summary>
        /// Reads app details for a store region and language.
        /// </summary>
        /// <param name="appId">Steam app ID.</param>
        /// <param name="countryCode">Store region for prices and currency. Use <see cref="CountryCode.Unknown"/> to omit it.</param>
        /// <param name="language">Language for store text. Use <see cref="Language.Unknown"/> to omit it.</param>
        /// <param name="token">Cancels the request and any retry delay.</param>
        /// <returns>Store details. A missing price does not mean the app is free.</returns>
        public async Task<SteamApp> GetSteamAppAsync(int appId, CountryCode countryCode,
            Language language, CancellationToken token = default)
        {
            var queryParameters = new QueryParametersBuilder();
            queryParameters.AppendParameter("appids", appId.ToString());
            if (countryCode != CountryCode.Unknown)
            {
                queryParameters.AppendParameter(
                    "cc", CountryCodeConverter.GetCountryCodeStringValue(countryCode)
                );
            }
            if (language != Language.Unknown)
            {
                queryParameters.AppendParameter("l", language.ToString().ToLowerInvariant());
            }

            var url = _config.SteamStoreBaseUrl + "/api/appdetails" + queryParameters;
            var app = await GetAsync(url, reader => ResponseReader.ReadDetails<SteamApp>(reader, appId), token).ConfigureAwait(false);
            if (app.SteamAppId != appId)
            {
                throw new SteamApiBadRequestException("Steam returned a different app ID.");
            }
            return app;
        }

        /// <summary>
        /// Reads featured apps by platform.
        /// </summary>
        /// <param name="token">Cancels the request and any retry delay.</param>
        public Task<FeaturedApps> GetFeaturedAppsAsync(CancellationToken token = default)
        {
            return GetFeaturedAppsAsync(CountryCode.Unknown, Language.Unknown, token);
        }

        /// <summary>
        /// Reads featured apps by platform for a store region.
        /// </summary>
        /// <param name="countryCode">Store region for prices and currency. Use <see cref="CountryCode.Unknown"/> to omit it.</param>
        /// <param name="token">Cancels the request and any retry delay.</param>
        public Task<FeaturedApps> GetFeaturedAppsAsync(CountryCode countryCode,
            CancellationToken token = default)
        {
            return GetFeaturedAppsAsync(countryCode, Language.Unknown, token);
        }

        /// <summary>
        /// Reads featured apps by platform for a store region and language.
        /// </summary>
        /// <param name="countryCode">Store region for prices and currency. Use <see cref="CountryCode.Unknown"/> to omit it.</param>
        /// <param name="language">Language for store text. Use <see cref="Language.Unknown"/> to omit it.</param>
        /// <param name="token">Cancels the request and any retry delay.</param>
        public async Task<FeaturedApps> GetFeaturedAppsAsync(CountryCode countryCode,
            Language language, CancellationToken token = default)
        {
            var queryParameters = new QueryParametersBuilder();
            if (countryCode != CountryCode.Unknown)
            {
                queryParameters.AppendParameter(
                    "cc", CountryCodeConverter.GetCountryCodeStringValue(countryCode)
                );
            }
            if (language != Language.Unknown)
            {
                queryParameters.AppendParameter("l", language.ToString().ToLowerInvariant());
            }

            var url = _config.SteamStoreBaseUrl + "/api/featured" + queryParameters;
            var apps = await GetAsync(url, ResponseReader.ReadStorePage<FeaturedApps>, token).ConfigureAwait(false);
            if (apps == null || (apps.FeaturedWin == null && apps.FeaturedMac == null &&
                apps.FeaturedLinux == null && apps.LargeCapsules == null))
            {
                throw new SteamApiBadRequestException("Steam did not return any featured app lists.");
            }
            return apps;
        }

        /// <summary>
        /// Reads featured items by category.
        /// </summary>
        /// <param name="token">Cancels the request and any retry delay.</param>
        public Task<FeaturedCategories> GetFeaturedCategoriesAsync(
            CancellationToken token = default)
        {
            return GetFeaturedCategoriesAsync(CountryCode.Unknown, Language.Unknown, token);
        }

        /// <summary>
        /// Reads featured items by category for a store region.
        /// </summary>
        /// <param name="countryCode">Store region for prices and currency. Use <see cref="CountryCode.Unknown"/> to omit it.</param>
        /// <param name="token">Cancels the request and any retry delay.</param>
        public Task<FeaturedCategories> GetFeaturedCategoriesAsync(CountryCode countryCode,
            CancellationToken token = default)
        {
            return GetFeaturedCategoriesAsync(countryCode, Language.Unknown, token);
        }

        /// <summary>
        /// Reads featured items by category for a store region and language.
        /// </summary>
        /// <param name="countryCode">Store region for prices and currency. Use <see cref="CountryCode.Unknown"/> to omit it.</param>
        /// <param name="language">Language for store text. Use <see cref="Language.Unknown"/> to omit it.</param>
        /// <param name="token">Cancels the request and any retry delay.</param>
        public async Task<FeaturedCategories> GetFeaturedCategoriesAsync(CountryCode countryCode,
            Language language, CancellationToken token = default)
        {
            var queryParameters = new QueryParametersBuilder();
            if (countryCode != CountryCode.Unknown)
            {
                queryParameters.AppendParameter(
                    "cc", CountryCodeConverter.GetCountryCodeStringValue(countryCode)
                );
            }
            if (language != Language.Unknown)
            {
                queryParameters.AppendParameter("l", language.ToString().ToLowerInvariant());
            }

            var url = _config.SteamStoreBaseUrl + "/api/featuredcategories" + queryParameters;
            var categories = await GetAsync(url, ResponseReader.ReadStorePage<FeaturedCategories>, token).ConfigureAwait(false);
            if (categories == null || (categories.ComingSoon == null && categories.NewReleases == null &&
                categories.TopSellers == null && categories.Specials == null && categories.Genres == null &&
                categories.TrailerSlideshow == null))
            {
                throw new SteamApiBadRequestException("Steam did not return any featured categories.");
            }
            return categories;
        }

        /// <summary>
        /// Reads package details.
        /// </summary>
        /// <param name="packageId">Steam package ID.</param>
        /// <param name="token">Cancels the request and any retry delay.</param>
        public Task<PackageInfo> GetPackageInfoAsync(int packageId,
            CancellationToken token = default)
        {
            return GetPackageInfoAsync(packageId, CountryCode.Unknown, Language.Unknown,
                                             token);
        }

        /// <summary>
        /// Reads package details for a store region.
        /// </summary>
        /// <param name="packageId">Steam package ID.</param>
        /// <param name="countryCode">Store region for prices and currency. Use <see cref="CountryCode.Unknown"/> to omit it.</param>
        /// <param name="token">Cancels the request and any retry delay.</param>
        public Task<PackageInfo> GetPackageInfoAsync(int packageId, CountryCode countryCode,
            CancellationToken token = default)
        {
            return GetPackageInfoAsync(packageId, countryCode, Language.Unknown, token);
        }

        /// <summary>
        /// Reads package details for a store region and language.
        /// </summary>
        /// <param name="packageId">Steam package ID.</param>
        /// <param name="countryCode">Store region for prices and currency. Use <see cref="CountryCode.Unknown"/> to omit it.</param>
        /// <param name="language">Language for store text. Use <see cref="Language.Unknown"/> to omit it.</param>
        /// <param name="token">Cancels the request and any retry delay.</param>
        public async Task<PackageInfo> GetPackageInfoAsync(int packageId, CountryCode countryCode,
            Language language, CancellationToken token = default)
        {
            var queryParameters = new QueryParametersBuilder();
            queryParameters.AppendParameter("packageids", packageId.ToString());
            if (countryCode != CountryCode.Unknown)
            {
                queryParameters.AppendParameter(
                    "cc", CountryCodeConverter.GetCountryCodeStringValue(countryCode)
                );
            }
            if (language != Language.Unknown)
            {
                queryParameters.AppendParameter("l", language.ToString().ToLowerInvariant());
            }

            var url = _config.SteamStoreBaseUrl + "/api/packagedetails" + queryParameters;
            var package = await GetAsync(url, reader => ResponseReader.ReadDetails<PackageInfo>(reader, packageId), token).ConfigureAwait(false);
            package.SteamPackageId = packageId;
            return package;
        }

        private async Task<T> GetAsync<T>(string url, Func<JsonReader, T> read, CancellationToken token)
        {
            using (var response = await SendAsync(_httpClient, url, key: null, token).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                using (var reader = await OpenBodyAsync(_httpClient, response, token).ConfigureAwait(false))
                {
                    return read(reader);
                }
            }
        }

        /// <summary>
        /// Returns after the headers arrive, so a broken error body cannot hide the status or prevent a retry.
        /// </summary>
        private async Task<HttpResponseMessage> SendAsync(HttpClient client, string url, string? key, CancellationToken token)
        {
            ObjectDisposedException.ThrowIf(_disposedValue, this);
            using (var stop = CancellationTokenSource.CreateLinkedTokenSource(token, _lifetime.Token))
            {
                try
                {
                    return await GetRetryPolicy().ExecuteAsync(ct => SendOnceAsync(client, url, key, ct), stop.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException error) when (stop.IsCancellationRequested)
                {
                    throw CreateCanceledError(error, token);
                }
            }
        }

        private async Task<HttpResponseMessage> SendOnceAsync(HttpClient client, string url, string? key, CancellationToken token)
        {
            using (var request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                if (key != null)
                {
                    // Handler settings can change until the first request.
                    if (!ReferenceEquals(_handler, CatalogHandler)) ValidateHandlers(_handler, CatalogHandler);
                    request.Headers.Add("x-webapi-key", key);
                }

                return await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Reports the token of the caller, or the token of the client after <see cref="Dispose"/>.
        /// </summary>
        private TaskCanceledException CreateCanceledError(Exception error, CancellationToken token)
        {
            return new TaskCanceledException(null, error, token.IsCancellationRequested ? token : _lifetime.Token);
        }

        private async Task<JsonTextReader> OpenBodyAsync(HttpClient client, HttpResponseMessage response,
            CancellationToken token)
        {
            byte[] body;
            // The client no longer controls the request after the headers, so the body needs its own limit.
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(token, _lifetime.Token))
            {
                timeout.CancelAfter(client.Timeout);
                try
                {
                    // Buffered bytes stay complete, even if a custom handler read the content stream before.
                    body = await response.Content.ReadAsByteArrayAsync(timeout.Token).ConfigureAwait(false);
                }
                catch (Exception error) when (timeout.IsCancellationRequested)
                {
                    // A transport can report a canceled read as an I/O error.
                    if (token.IsCancellationRequested || _lifetime.IsCancellationRequested) throw CreateCanceledError(error, token);

                    var message = $"Steam did not send the response body in {client.Timeout.TotalSeconds} seconds.";
                    throw new TaskCanceledException(message, new TimeoutException(message, error));
                }
            }

            return ResponseReader.Open(new MemoryStream(body), response.Content.Headers.ContentType?.CharSet);
        }

        #region IDisposable Implementation

        /// <summary>
        /// Cancels active requests and retry delays, and disposes both the catalog and store HTTP clients.
        /// </summary>
        public void Dispose()
        {
            if (!_disposedValue)
            {
                _disposedValue = true;

                try
                {
                    _lifetime.Cancel();
                }
                finally
                {
                    try
                    {
                        _httpClient.Dispose();
                    }
                    finally
                    {
                        _catalogClient.Dispose();
                    }
                }
            }
        }

        #endregion

        /// <summary>
        /// The caller owns the final response. Dispose of each earlier response before the delay.
        /// </summary>
        private AsyncRetryPolicy<HttpResponseMessage> GetRetryPolicy()
        {
            return Policy.HandleResult<HttpResponseMessage>(
                r => r.StatusCode >= HttpStatusCode.InternalServerError
            )
            .WaitAndRetryAsync(
                _config.RetryAttempts,
                attempt => TimeSpan.FromSeconds(Math.Pow(_config.RetryBackoffExponent, attempt)),
                (outcome, delay) => outcome.Result.Dispose()
            );
        }
    }
}
