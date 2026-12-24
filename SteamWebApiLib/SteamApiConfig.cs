using System;

namespace SteamWebApiLib
{
    /// <summary>
    /// Configures the Steam endpoints, catalog key and retry delays.
    /// </summary>
    public sealed class SteamApiConfig
    {
        /// <summary>
        /// The Web API address for news and reviews. Catalog requests require the default HTTPS origin.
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
        /// The number of retries for HTTP responses with a status of 500 or higher.
        /// </summary>
        public int RetryAttempts { get; set; } = 2;

        /// <summary>
        /// The base for retry delays in seconds. A base of 2 gives delays of 2, 4 and 8 seconds for three retries.
        /// </summary>
        public int RetryBackoffExponent { get; set; } = 2;

        /// <summary>
        /// The time limit for the headers of each attempt, and again for the body of the final response.
        /// The client reads it once, at its creation. Use a positive time below 25 days or <see cref="System.Threading.Timeout.InfiniteTimeSpan"/>.
        /// </summary>
        public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(100);


        /// <summary>
        /// Uses the default Steam endpoints and retry policy.
        /// </summary>
        public SteamApiConfig()
        {
        }
    }
}
