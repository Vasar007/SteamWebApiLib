using Newtonsoft.Json;

namespace SteamWebApiLib.Models.News
{
    /// <summary>
    /// News for the requested app.
    /// </summary>
    public class SteamAppNews
    {
        /// <summary>
        /// The Steam app ID.
        /// </summary>
        [JsonProperty("appid")]
        public int AppId { get; set; }

        /// <summary>
        /// The announcements returned for this app.
        /// </summary>
        [JsonProperty("newsitems")]
        public NewsItem[]? NewsItems { get; set; }

        /// <summary>
        /// The number of all news items of the app, not only of the returned ones.
        /// </summary>
        [JsonProperty("count")]
        public long Count { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="SteamAppNews"/>.
        /// </summary>
        public SteamAppNews()
        {
        }
    }
}
