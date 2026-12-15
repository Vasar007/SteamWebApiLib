using Newtonsoft.Json;

namespace SteamWebApiLib.Models.BriefInfo
{
    /// <summary>
    /// The catalog entries from all requested pages.
    /// </summary>
    public class SteamAppBriefInfoList
    {
        /// <summary>
        /// Catalog entries in the order that Steam returned them. Direct JSON reads can omit the list or include null entries.
        /// </summary>
        [JsonProperty("apps")]
        public SteamAppBriefInfo?[]? Apps { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="SteamAppBriefInfoList"/>.
        /// </summary>
        public SteamAppBriefInfoList()
        {
        }
    }
}
