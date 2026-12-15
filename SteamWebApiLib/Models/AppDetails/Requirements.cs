using Newtonsoft.Json;

namespace SteamWebApiLib.Models.AppDetails
{
    /// <summary>
    /// System requirements for one platform.
    /// </summary>
    public class Requirements
    {
        /// <summary>
        /// The minimum system requirements.
        /// </summary>
        [JsonProperty("minimum", NullValueHandling = NullValueHandling.Ignore)]
        public string? Minimum { get; set; }

        /// <summary>
        /// The recommended system requirements.
        /// </summary>
        [JsonProperty("recommended", NullValueHandling = NullValueHandling.Ignore)]
        public string? Recommended { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="Requirements"/>.
        /// </summary>
        public Requirements()
        {
        }
    }
}
