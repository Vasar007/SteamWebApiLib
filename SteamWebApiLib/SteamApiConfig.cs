using System;

namespace SteamWebApiLib;

/// <summary>
/// Configures the Steam endpoints, catalog key and retry delays.
/// </summary>
public sealed class SteamApiConfig
{
    internal const int MaxCatalogPageSize = 50_000;

    /// <summary>
    /// The Web API address for news and reviews. Catalog requests require the default HTTPS origin.
    /// Steam describes this public host in the <see href="https://partner.steamgames.com/doc/webapi_overview">Web API overview</see>.
    /// </summary>
    public string SteamPoweredBaseUrl { get; set; } = "https://api.steampowered.com";

    /// <summary>
    /// The Steam Storefront API URL.
    /// </summary>
    public string SteamStoreBaseUrl { get; set; } = "https://store.steampowered.com";

    /// <summary>
    /// The 32-character hexadecimal Web API key. Only catalog requests use this key.
    /// </summary>
    public string? ApiKey { get; set; }

    /// <summary>
    /// Request only games on every catalog page. By default the catalog also includes
    /// downloadable content, software, videos and hardware.
    /// </summary>
    public bool CatalogGamesOnly { get; set; }

    /// <summary>
    /// The number of apps in one catalog request, from 1 to 50000. The default is the largest page that Steam allows.
    /// A smaller page gives smaller responses, but the catalog can need more requests.
    /// Steam documents the limit in <see href="https://partner.steamgames.com/doc/webapi/IStoreService#GetAppList">max_results</see>.
    /// </summary>
    public int CatalogPageSize { get; set; } = MaxCatalogPageSize;

    /// <summary>
    /// The number of retries for HTTP responses with a status of 500 or higher.
    /// Steam explains its <see href="https://partner.steamgames.com/doc/webapi_overview/responses#status_codes">HTTP status codes</see>.
    /// </summary>
    public int RetryAttempts { get; set; } = 2;

    /// <summary>
    /// The base for retry delays in seconds. A base of 2 gives delays of 2, 4 and 8 seconds for three retries.
    /// </summary>
    public int RetryBackoffExponent { get; set; } = 2;

    /// <summary>
    /// The time limit for the headers of each attempt, and again for the body of the final response.
    /// The client reads it once, at its creation. The largest limit is <see cref="int.MaxValue"/> milliseconds.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(100);

    /// <summary>
    /// The longest time that the default client reuses one connection. A new connection asks DNS for the address again.
    /// The client reads it once, at its creation. Handlers from <see cref="SteamApiClient.CreateWithHandlers"/> keep their own limit.
    /// See the <see href="https://learn.microsoft.com/en-us/dotnet/fundamentals/networking/http/httpclient-guidelines#dns-behavior">guidelines for HttpClient</see>.
    /// </summary>
    public TimeSpan ConnectionLifetime { get; set; } = TimeSpan.FromMinutes(15);


    /// <summary>
    /// Uses the default Steam endpoints and retry policy.
    /// </summary>
    public SteamApiConfig()
    {
    }
}
