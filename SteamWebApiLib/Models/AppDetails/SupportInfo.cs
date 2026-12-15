using Newtonsoft.Json;

namespace SteamWebApiLib.Models.AppDetails
{
    /// <summary>
    /// Contact details for product support.
    /// </summary>
    public class SupportInfo
    {
        /// <summary>
        /// The support website.
        /// </summary>
        [JsonProperty("url")]
        public string? Url { get; set; }

        /// <summary>
        /// The support email address.
        /// </summary>
        [JsonProperty("email")]
        public string? Email { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="SupportInfo"/>.
        /// </summary>
        public SupportInfo()
        {
        }
    }
}
