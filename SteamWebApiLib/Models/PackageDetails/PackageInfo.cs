using System;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using SteamWebApiLib.Models.AppDetails;
using SteamWebApiLib.Models.Common;

namespace SteamWebApiLib.Models.PackageDetails
{
    /// <summary>
    /// Steam Store package details and purchase options.
    /// </summary>
    public class PackageInfo
    {
        /// <summary>
        /// The display name of the package.
        /// </summary>
        [JsonProperty("name")]
        public string? Name { get; set; }

        /// <summary>
        /// The package ID from the request.
        /// </summary>
        public int SteamPackageId { get; set; }

        /// <summary>
        /// The text shown with the purchase option.
        /// </summary>
        [JsonProperty("purchase_text")]
        public string? PurchaseText { get; set; }

        /// <summary>
        /// The main package image URL.
        /// </summary>
        [JsonProperty("page_image")]
        public string? PageImage { get; set; }

        /// <summary>
        /// The URL of the small package logo.
        /// </summary>
        [JsonProperty("small_logo")]
        public string? SmallLogo { get; set; }

        /// <summary>
        /// Apps included in this package.
        /// </summary>
        [JsonProperty("apps")]
        public PackageApp[]? Apps { get; set; }

        /// <summary>
        /// The regional package price.
        /// </summary>
        [JsonProperty("price")]
        public PriceOverview? Price { get; set; }

        /// <summary>
        /// The platforms listed on the store page.
        /// </summary>
        [JsonProperty("platforms")]
        public Platforms? Platforms { get; set; }

        /// <summary>
        /// The controller support for this package.
        /// </summary>
        [JsonProperty("controller")]
        public FullGamepadSupport? Controller { get; set; }

        /// <summary>
        /// The release status and date text.
        /// </summary>
        [JsonProperty("release_date")]
        public ReleaseDate? ReleaseDate { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="PackageInfo"/>.
        /// </summary>
        public PackageInfo()
        {
        }

        /// <summary>
        /// Reads app details from a JSON object. A JSON null value returns null.
        /// </summary>
        [Obsolete("This method reads an app, not a package. Use SteamApp.FromJson for app JSON or SteamApiClient.GetPackageInfoAsync for a package. The next major version removes this method.")]
        public static SteamApp? FromJson(string json)
        {
            var serializerSettings = new JsonSerializerSettings
            {
                MetadataPropertyHandling = MetadataPropertyHandling.Ignore,
                DateParseHandling = DateParseHandling.None,
                Converters = {
                    new IsoDateTimeConverter { DateTimeStyles = DateTimeStyles.AssumeUniversal }
                },
            };

            return JsonConvert.DeserializeObject<SteamApp>(json, serializerSettings);
        }

        #region Object Overridden Methods

        /// <inheritdoc/>
        public override string? ToString() => Name ?? string.Empty;

        #endregion
    }
}
