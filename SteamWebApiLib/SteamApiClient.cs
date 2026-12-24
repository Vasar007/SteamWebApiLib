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
    /// Transport errors and cancellation reach the caller without another attempt.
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

            var policy = GetRetryPolicy();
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

                var send = policy.ExecuteAsync(ct => SendCatalogRequestAsync(url, key, ct), token);
                using (var response = await send)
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

                    // Bound the successful body read separately after the headers arrive.
                    using var bodyTimeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                    bodyTimeout.CancelAfter(_catalogClient.Timeout);
                    await response.Content.LoadIntoBufferAsync(bodyTimeout.Token);
                    using (var stream = await response.Content.ReadAsStreamAsync(bodyTimeout.Token))
                    {
                        var charset = response.Content.Headers.ContentType?.CharSet;
                        cursor = CatalogPageReader.Read(stream, charset, apps, cursor, token);
                    }
                }
                token.ThrowIfCancellationRequested();
            }
            while (cursor != 0);

            return new SteamAppBriefInfoList { Apps = apps.ToArray() };
        }

        private async Task<HttpResponseMessage> SendCatalogRequestAsync(string url, string key, CancellationToken token)
        {
            // Handler settings can change until the first request.
            if (!ReferenceEquals(_handler, CatalogHandler)) ValidateHandlers(_handler, CatalogHandler);
            using (var request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                request.Headers.Add("x-webapi-key", key);
                return await _catalogClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
            }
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
            var json = await GetStringAsync(url, token);
            var page = (JObject.Parse(json)["response"] as JObject)?.ToObject<ReviewsResponse>();
            var count = page?.QuerySummary?.NumReviews;
            if (page == null || (page.Reviews == null && count != 0) || (page.Reviews is { Count: 0 } && count > 0))
            {
                throw new SteamApiBadRequestException("Steam did not return a page of reviews.");
            }

            // Steam omits the list on the page after the last review.
            page.Reviews ??= new List<Review>();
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
            var json = await GetStringAsync(url, token);
            var payload = JObject.Parse(json)["appnews"] as JObject;
            var news = payload?.ToObject<SteamAppNews>();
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
        public async Task<SteamApp> GetSteamAppAsync(int appId, CancellationToken token = default)
        {
            return await GetSteamAppAsync(appId, CountryCode.Unknown, Language.Unknown, token);
        }

        /// <summary>
        /// Reads app details for a store region.
        /// </summary>
        /// <param name="appId">Steam app ID.</param>
        /// <param name="countryCode">Store region for prices and currency. Use <see cref="CountryCode.Unknown"/> to omit it.</param>
        /// <param name="token">Cancels the request and any retry delay.</param>
        /// <returns>Store details. A missing price does not mean the app is free.</returns>
        public async Task<SteamApp> GetSteamAppAsync(int appId, CountryCode countryCode,
            CancellationToken token = default)
        {
            return await GetSteamAppAsync(appId, countryCode, Language.Unknown, token);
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
            var json = await GetStringAsync(url, token);
            var app = ReadDetails<SteamApp>(json, appId);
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
        public async Task<FeaturedApps> GetFeaturedAppsAsync(CancellationToken token = default)
        {
            return await GetFeaturedAppsAsync(CountryCode.Unknown, Language.Unknown, token);
        }

        /// <summary>
        /// Reads featured apps by platform for a store region.
        /// </summary>
        /// <param name="countryCode">Store region for prices and currency. Use <see cref="CountryCode.Unknown"/> to omit it.</param>
        /// <param name="token">Cancels the request and any retry delay.</param>
        public async Task<FeaturedApps> GetFeaturedAppsAsync(CountryCode countryCode,
            CancellationToken token = default)
        {
            return await GetFeaturedAppsAsync(countryCode, Language.Unknown, token);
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
            var data = await GetStoreResponseAsync(url, "status", token);
            var apps = data.ToObject<FeaturedApps>();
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
        public async Task<FeaturedCategories> GetFeaturedCategoriesAsync(
            CancellationToken token = default)
        {
            return await GetFeaturedCategoriesAsync(CountryCode.Unknown, Language.Unknown, token);
        }

        /// <summary>
        /// Reads featured items by category for a store region.
        /// </summary>
        /// <param name="countryCode">Store region for prices and currency. Use <see cref="CountryCode.Unknown"/> to omit it.</param>
        /// <param name="token">Cancels the request and any retry delay.</param>
        public async Task<FeaturedCategories> GetFeaturedCategoriesAsync(CountryCode countryCode,
            CancellationToken token = default)
        {
            return await GetFeaturedCategoriesAsync(countryCode, Language.Unknown, token);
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
            var data = await GetStoreResponseAsync(url, "status", token);
            var categories = data.ToObject<FeaturedCategories>();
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
        public async Task<PackageInfo> GetPackageInfoAsync(int packageId,
            CancellationToken token = default)
        {
            return await GetPackageInfoAsync(packageId, CountryCode.Unknown, Language.Unknown,
                                             token);
        }

        /// <summary>
        /// Reads package details for a store region.
        /// </summary>
        /// <param name="packageId">Steam package ID.</param>
        /// <param name="countryCode">Store region for prices and currency. Use <see cref="CountryCode.Unknown"/> to omit it.</param>
        /// <param name="token">Cancels the request and any retry delay.</param>
        public async Task<PackageInfo> GetPackageInfoAsync(int packageId, CountryCode countryCode,
            CancellationToken token = default)
        {
            return await GetPackageInfoAsync(packageId, countryCode, Language.Unknown, token);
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
            var json = await GetStringAsync(url, token);
            var package = ReadDetails<PackageInfo>(json, packageId);
            package.SteamPackageId = packageId;
            return package;
        }

        private async Task<string> GetStringAsync(string url, CancellationToken token)
        {
            using (var response = await GetRetryPolicy().ExecuteAsync(ct => _httpClient.GetAsync(url, ct), token))
            {
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync();
            }
        }

        private async Task<JObject> GetStoreResponseAsync(string url, string status, CancellationToken token)
        {
            var json = await GetStringAsync(url, token);
            var data = JObject.Parse(json);
            if (data[status]?.ToString() != "1")
            {
                throw new SteamApiBadRequestException("Steam did not return a successful response.");
            }
            return data;
        }

        private static T ReadDetails<T>(string json, int id) where T : class
        {
            const string invalid = "Steam did not return details for the requested ID.";
            var key = id.ToString(CultureInfo.InvariantCulture);
            using (var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None })
            {
                reader.Read();
                T? data = null;
                var success = false;
                foreach (var entry in JsonObjectFields.Read(reader, new HashSet<string>()))
                {
                    if (entry != key) continue;

                    foreach (var field in JsonObjectFields.Read(reader, new HashSet<string>()))
                    {
                        if (field == "success")
                        {
                            success = reader.TokenType == JsonToken.Boolean && reader.Value is true;
                            if (!success) throw new SteamApiBadRequestException(invalid);
                        }
                        else if (field == "data" && reader.TokenType == JsonToken.StartObject)
                        {
                            var serializer = JsonSerializer.CreateDefault();
                            // The outer reader checks for trailing content after the entire response.
                            serializer.CheckAdditionalContent = false;
                            data = serializer.Deserialize<T>(reader);
                        }
                    }
                }
                if (!success || data == null || reader.Read()) throw new SteamApiBadRequestException(invalid);
                return data;
            }
        }

        #region IDisposable Implementation

        /// <summary>
        /// Disposes both the catalog and store HTTP clients.
        /// </summary>
        public void Dispose()
        {
            if (!_disposedValue)
            {
                _disposedValue = true;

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
