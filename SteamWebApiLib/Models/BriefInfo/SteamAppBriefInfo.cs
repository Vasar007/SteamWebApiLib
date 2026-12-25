using Newtonsoft.Json;

namespace SteamWebApiLib.Models.BriefInfo
{
    /// <summary>
    /// A catalog entry with its app ID and display name.
    /// </summary>
    public class SteamAppBriefInfo
    {
        /// <summary>
        /// The Steam app ID.
        /// </summary>
        [JsonProperty("appid")]
        public int AppId { get; set; }

        /// <summary>
        /// The display name of the app.
        /// </summary>
        [JsonProperty("name")]
        public string? Name { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="SteamAppBriefInfo"/>.
        /// </summary>
        public SteamAppBriefInfo()
        {
        }

        #region Object Overridden Methods

        /// <inheritdoc/>
        public override string? ToString() => Name ?? string.Empty;

        #endregion
    }
}
