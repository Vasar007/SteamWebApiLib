using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using SteamWebApiLib.Models.Common;

namespace SteamWebApiLib.Models.Featured
{
    /// <summary>
    /// Featured items grouped by platform and placement.
    /// </summary>
    public class FeaturedApps
    {
        /// <summary>
        /// Items with large promotional images.
        /// </summary>
        [JsonProperty("large_capsules")]
        public SteamAppInfo?[]? LargeCapsules { get; set; }

        /// <summary>
        /// Featured items for Windows.
        /// </summary>
        [JsonProperty("featured_win")]
        public SteamAppInfo?[]? FeaturedWin { get; set; }

        /// <summary>
        /// Featured items for macOS.
        /// </summary>
        [JsonProperty("featured_mac")]
        public SteamAppInfo?[]? FeaturedMac { get; set; }

        /// <summary>
        /// Featured items for Linux.
        /// </summary>
        [JsonProperty("featured_linux")]
        public SteamAppInfo?[]? FeaturedLinux { get; set; }

        /// <summary>
        /// The store layout identifier.
        /// </summary>
        [JsonProperty("layout")]
        public string? Layout { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="FeaturedApps"/>.
        /// </summary>
        public FeaturedApps()
        {
        }

        /// <summary>
        /// Reads featured apps from JSON. A JSON null value returns null.
        /// </summary>
        public static FeaturedApps? FromJson(string json)
        {

            var serializerSettings = new JsonSerializerSettings
            {
                MetadataPropertyHandling = MetadataPropertyHandling.Ignore,
                DateParseHandling = DateParseHandling.None,
                Converters =
                {
                    new ControllerSupportConverter(),
                    new IsoDateTimeConverter { DateTimeStyles = DateTimeStyles.AssumeUniversal }
                },
            };

            return JsonConvert.DeserializeObject<FeaturedApps>(json, serializerSettings);
        }
    }
}
