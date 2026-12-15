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
        /// <summary>
        /// An HTTP client to use if pooling connections.
        /// </summary>
        private readonly HttpClient _httpClient;
        private readonly HttpClient _catalogClient;

        private const string CatalogOrigin = "https://api.steampowered.com";
        private const string CatalogUrl = CatalogOrigin + "/IStoreService/GetAppList/v1/" +
            "?include_games=true&include_dlc=true&include_software=true&include_videos=true&include_hardware=true";

        /// <summary>
        /// Contains additional data which client uses in requests.
        /// </summary>
        private readonly SteamApiConfig _config;

        /// <summary>
        /// Flag to detect redundant dispose calls.
        /// </summary>
        private bool _disposedValue;


        /// <summary>
        /// Initilaizes client to interact with Steam API.
        /// </summary>
        /// <param name="config">Client configuration.</param>
        public SteamApiClient(SteamApiConfig config = null)
            : this(config, new HttpClientHandler(), new HttpClientHandler { AllowAutoRedirect = false })
        {
        }

        internal SteamApiClient(SteamApiConfig config, HttpMessageHandler handler)
            : this(config, handler, null)
        {
        }

        private SteamApiClient(SteamApiConfig config, HttpMessageHandler handler, HttpMessageHandler catalogHandler)
        {
            _config = config ?? new SteamApiConfig();
            _httpClient = new HttpClient(handler);
            _catalogClient = new HttpClient(catalogHandler ?? handler, disposeHandler: catalogHandler != null);
        }


        /// <summary>
        /// Reads all pages of the Steam Store catalog. Set <see cref="SteamApiConfig.ApiKey"/> first.
        /// </summary>
        /// <param name="token">Cancels the catalog request.</param>
        /// <returns>App IDs and names in catalog order.</returns>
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
            var apps = new List<SteamAppBriefInfo>();
            int cursor = 0;
            do
            {
                var url = CatalogUrl;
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
                        throw new HttpRequestException($"The Steam catalog returned HTTP {(int)response.StatusCode}.");
                    }

                    var body = await response.Content.ReadAsStringAsync();
                    cursor = ReadCatalogPage(body, apps, cursor);
                }
                token.ThrowIfCancellationRequested();
            }
            while (cursor != 0);

            return new SteamAppBriefInfoList { Apps = apps.ToArray() };
        }

        private async Task<HttpResponseMessage> SendCatalogRequestAsync(string url, string key, CancellationToken token)
        {
            using (var request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                request.Headers.Add("x-webapi-key", key);
                return await _catalogClient.SendAsync(request, token);
            }
        }

        private static int ReadCatalogPage(string body, List<SteamAppBriefInfo> apps, int cursor)
        {
            const string invalidPage = "Steam returned an incomplete catalog page.";
            JObject root;
            try
            {
                using (var reader = new JsonTextReader(new StringReader(body)))
                {
                    reader.DateParseHandling = DateParseHandling.None;
                    var settings = new JsonLoadSettings
                    {
                        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error,
                    };
                    root = JObject.Load(reader, settings);
                    if (reader.Read())
                    {
                        throw new SteamApiBadRequestException(invalidPage);
                    }
                }
            }
            catch (JsonException)
            {
                throw new SteamApiBadRequestException(invalidPage);
            }

            var page = root["response"] as JObject;
            var items = page?["apps"] as JArray;
            var more = page?["have_more_results"];
            if (root["error"] != null || page?["error"] != null || items == null ||
                items.Count == 0 || (more != null && more.Type != JTokenType.Boolean))
            {
                throw new SteamApiBadRequestException(invalidPage);
            }

            foreach (var item in items)
            {
                var app = item as JObject;
                var appId = ReadAppId(app?["appid"]);
                var name = app?["name"];
                if (appId <= cursor || name?.Type != JTokenType.String)
                {
                    throw new SteamApiBadRequestException(invalidPage);
                }
                apps.Add(new SteamAppBriefInfo { AppId = appId, Name = (string)name });
                cursor = appId;
            }

            if (more == null || !(bool)more)
            {
                return 0;
            }

            if (ReadAppId(page["last_appid"]) != cursor)
            {
                throw new SteamApiBadRequestException("Steam returned an invalid catalog cursor.");
            }
            return cursor;
        }

        private static int ReadAppId(JToken value)
        {
            if (value?.Type == JTokenType.Integer && value is JValue number &&
                number.Value is long id && id > 0 && id <= int.MaxValue)
            {
                return (int)id;
            }
            throw new SteamApiBadRequestException("Steam returned an invalid catalog app ID.");
        }

        /// <summary>
        /// Retrieves reviews data for the specified application.
        /// </summary>  
        /// <param name="request">A set of parameters for request.</param>
        /// <param name="token">Propogates notification that operation should be cancelled.</param>
        /// <returns>Reviews data for specified steam application.</returns>
        public async Task<ReviewsResponse> GetReviewsAsync(GetReviewsRequest request,
            CancellationToken token = default)
        {
            // Another option: https://partner.steamgames.com/doc/store/getreviews

            var queryParameters = new QueryParametersBuilder();
            queryParameters.AppendParameter("json", "1");
            queryParameters.AppendParameter("filter", request.Filter.ToString().ToLowerInvariant());
            queryParameters.AppendParameter("language", request.Language);
            queryParameters.AppendParameter("review_type", request.ReviewType.ToString().ToLowerInvariant());
            var purchase = request.PurchaseType == ReviewPurchaseType.SteamPurchase ? "steam"
                : request.PurchaseType == ReviewPurchaseType.NonSteamPurchase ? "non_steam_purchase" : "all";
            queryParameters.AppendParameter("purchase_type", purchase);
            if (request.DayRange.HasValue)
            {
                queryParameters.AppendParameter("day_range", request.DayRange.Value.ToString());
            }
            if (!string.IsNullOrWhiteSpace(request.Cursor))
            {
                queryParameters.AppendParameter("cursor", request.Cursor);
            }
            else if (request.StartOffset.HasValue)
            {
                queryParameters.AppendParameter(
                    "start_offset", request.StartOffset.Value.ToString()
                );
            }

            var url = _config.SteamStoreBaseUrl + $"/appreviews/{request.AppId}" + queryParameters;
            var data = await GetStoreResponseAsync(url, "success", token);
            if (!(data["reviews"] is JArray))
            {
                throw new SteamApiBadRequestException("Steam did not return a list of reviews.");
            }
            return data.ToObject<ReviewsResponse>();
        }

        /// <summary>
        /// Retrieves news data for the specified application.
        /// </summary>  
        /// <param name="request">A set of parameters for request.</param>
        /// <param name="token">Propogates notification that operation should be cancelled.</param>
        /// <returns>News for specified steam application.</returns>
        public async Task<SteamAppNews> GetAppNewsAsync(GetNewsRequest request,
            CancellationToken token = default)
        {
            var queryParameters = new QueryParametersBuilder();
            queryParameters.AppendParameter("format", "json");
            queryParameters.AppendParameter("appid", request.AppId.ToString());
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
            if (news?.AppId != request.AppId || news.NewsItems == null)
            {
                throw new SteamApiBadRequestException("Steam returned an invalid news response.");
            }
            return news;
        }

        /// <summary>
        /// Retrieves details for the specified application.
        /// </summary>  
        /// <param name="appId">Steam App ID.</param>
        /// <param name="token">Propogates notification that operation should be cancelled.</param>
        /// <returns>Details for an application in the steam store.</returns>
        public async Task<SteamApp> GetSteamAppAsync(int appId, CancellationToken token = default)
        {
            return await GetSteamAppAsync(appId, CountryCode.Unknown, Language.Unknown, token);
        }

        /// <summary>
        /// Retrieves details for the specified application. Some of the data in response may vary 
        /// for a given country code.
        /// </summary>  
        /// <param name="appId">Steam App ID.</param>
        /// <param name="countryCode">
        /// Two letter country code to customise currency and date values.
        /// </param>
        /// <param name="token">Propogates notification that operation should be cancelled.</param>
        /// <returns>Details for an application in the steam store.</returns>
        public async Task<SteamApp> GetSteamAppAsync(int appId, CountryCode countryCode,
            CancellationToken token = default)
        {
            return await GetSteamAppAsync(appId, countryCode, Language.Unknown, token);
        }

        /// <summary>
        /// Retrieves details for the specified application. Some of the data in response may vary 
        /// for a given country code and language.
        /// </summary>  
        /// <param name="appId">Steam App ID.</param>
        /// <param name="countryCode">
        /// Two letter country code to customise currency and date values.
        /// </param>
        /// <param name="language">
        /// Full name of the language in english used for string localization e.g. title, 
        /// description, release dates.
        /// </param>
        /// <param name="token">Propogates notification that operation should be cancelled.</param>
        /// <returns>Details for an application in the steam store.</returns>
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
        /// Retrieves a list of featured items.
        /// </summary>  
        /// <param name="token">Propogates notification that operation should be cancelled.</param>
        /// <returns>A list of featured items in the steam store.</returns>
        public async Task<FeaturedApps> GetFeaturedAppsAsync(CancellationToken token = default)
        {
            return await GetFeaturedAppsAsync(CountryCode.Unknown, Language.Unknown, token);
        }

        /// <summary>
        /// Retrieves a list of featured items. Some of the data in response may vary for a given 
        /// country code.
        /// </summary>  
        /// <param name="countryCode">
        /// Two letter country code to customise currency and date values.
        /// </param>
        /// <param name="token">Propogates notification that operation should be cancelled.</param>
        /// <returns>A list of featured items in the steam store.</returns>
        public async Task<FeaturedApps> GetFeaturedAppsAsync(CountryCode countryCode,
            CancellationToken token = default)
        {
            return await GetFeaturedAppsAsync(countryCode, Language.Unknown, token);
        }

        /// <summary>
        /// Retrieves a list of featured items. Some of the data in response may vary for a given 
        /// country code and language.
        /// </summary>  
        /// <param name="countryCode">
        /// Two letter country code to customise currency and date values.
        /// </param>
        /// <param name="language">
        /// Full name of the language in english used for string localization e.g. name, 
        /// description.
        /// </param>
        /// <param name="token">Propogates notification that operation should be cancelled.</param>
        /// <returns>A list of featured items in the steam store.</returns>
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
            return data.ToObject<FeaturedApps>();
        }

        /// <summary>
        /// Retrieves a list of featured items, grouped by category.
        /// </summary>  
        /// <param name="token">Propogates notification that operation should be cancelled.</param>
        /// <returns>A list of featured items, grouped by category, in the steam store.</returns>
        public async Task<FeaturedCategories> GetFeaturedCategoriesAsync(
            CancellationToken token = default)
        {
            return await GetFeaturedCategoriesAsync(CountryCode.Unknown, Language.Unknown, token);
        }

        /// <summary>
        /// Retrieves a list of featured items, grouped by category. Some of the data in response 
        /// may vary for a given country code.
        /// </summary>  
        /// <param name="countryCode">
        /// Two letter country code to customise currency and date values.
        /// </param>
        /// <param name="token">Propogates notification that operation should be cancelled.</param>
        /// <returns>A list of featured items, grouped by category, in the steam store.</returns>
        public async Task<FeaturedCategories> GetFeaturedCategoriesAsync(CountryCode countryCode,
            CancellationToken token = default)
        {
            return await GetFeaturedCategoriesAsync(countryCode, Language.Unknown, token);
        }

        /// <summary>
        /// Retrieves a list of featured items, grouped by category. Some of the data in response 
        /// may vary for a given country code and language.
        /// </summary>  
        /// <param name="countryCode">
        /// Two letter country code to customise currency and date values.
        /// </param>
        /// <param name="language">
        /// Full name of the language in english used for string localization e.g. name, 
        /// description.
        /// </param>
        /// <param name="token">Propogates notification that operation should be cancelled.</param>
        /// <returns>A list of featured items, grouped by category, in the steam store.</returns>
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
            return data.ToObject<FeaturedCategories>();
        }

        /// <summary>
        /// Retrieves details for the specified package.
        /// </summary>  
        /// <param name="packageId">Steam package ID.</param>
        /// <param name="token">Propogates notification that operation should be cancelled.</param>
        /// <returns>Details for a package in the steam store.</returns>
        public async Task<PackageInfo> GetPackageInfoAsync(int packageId,
            CancellationToken token = default)
        {
            return await GetPackageInfoAsync(packageId, CountryCode.Unknown, Language.Unknown,
                                             token);
        }

        /// <summary>
        /// Retrieves details for the specified package. Some of the data in response may vary for 
        /// a given country code.
        /// </summary>  
        /// <param name="packageId">Steam package ID.</param>
        /// <param name="countryCode">
        /// Two letter country code to customise currency and date values.
        /// </param>
        /// <param name="token">Propogates notification that operation should be cancelled.</param>
        /// <returns>Details for a package in the steam store.</returns>
        public async Task<PackageInfo> GetPackageInfoAsync(int packageId, CountryCode countryCode,
            CancellationToken token = default)
        {
            return await GetPackageInfoAsync(packageId, countryCode, Language.Unknown, token);
        }

        /// <summary>
        /// Retrieves details for the specified package. Some of the data in response may vary for 
        /// a given country code and language.
        /// </summary>  
        /// <param name="packageId">Steam package ID.</param>
        /// <param name="countryCode">
        /// Two letter country code to customise currency and date values.
        /// </param>
        /// <param name="language">
        /// Full name of the language in english used for string localization e.g. title, 
        /// description, release dates.
        /// </param>
        /// <param name="token">Propogates notification that operation should be cancelled.</param>
        /// <returns>Details for a package in the steam store.</returns>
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
            var results = JsonConvert.DeserializeObject<Dictionary<string, StoreResult<T>>>(json);
            if (results == null || !results.TryGetValue(id.ToString(CultureInfo.InvariantCulture), out var result) ||
                result?.Success != true || result.Data == null)
            {
                throw new SteamApiBadRequestException("Steam did not return details for the requested ID.");
            }
            return result.Data;
        }

        private sealed class StoreResult<T>
        {
            [JsonProperty("success")]
            public bool Success { get; set; }

            [JsonProperty("data")]
            public T Data { get; set; }
        }

        #region IDisposable Implementation

        /// <summary>
        /// Clears managed resources. This class disposes only <see cref="HttpClient" />.
        /// </summary>
        public void Dispose()
        {
            if (!_disposedValue)
            {
                _disposedValue = true;

                _httpClient.Dispose();
                _catalogClient.Dispose();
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
