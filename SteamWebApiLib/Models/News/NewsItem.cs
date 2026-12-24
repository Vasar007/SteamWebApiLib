using System;
using Newtonsoft.Json;

namespace SteamWebApiLib.Models.News
{
    /// <summary>
    /// One announcement from a Steam news feed.
    /// </summary>
    public class NewsItem
    {
        /// <summary>
        /// The global news item ID.
        /// </summary>
        [JsonProperty("gid")]
        public long Gid { get; set; }

        /// <summary>
        /// The display title.
        /// </summary>
        [JsonProperty("title")]
        public string? Title { get; set; }

        /// <summary>
        /// The link to the announcement.
        /// </summary>
        [JsonProperty("url")]
        public string? Url { get; set; }

        /// <summary>
        /// Whether the link leads to an external site.
        /// </summary>
        [JsonProperty("is_external_url")]
        public bool IsExternalUrl { get; set; }

        /// <summary>
        /// The author of the announcement.
        /// </summary>
        [JsonProperty("author")]
        public string? Author { get; set; }

        /// <summary>
        /// The announcement text.
        /// </summary>
        [JsonProperty("contents")]
        public string? Contents { get; set; }

        /// <summary>
        /// The display label for the feed.
        /// </summary>
        [JsonProperty("feedlabel")]
        public string? FeedLabel { get; set; }

        [JsonProperty("date")]
        internal long DateInternal { get; set; }

        /// <summary>
        /// The publication time in UTC.
        /// </summary>
        public DateTimeOffset Date => DateTimeOffset.FromUnixTimeSeconds(DateInternal);

        /// <summary>
        /// The source feed name.
        /// </summary>
        [JsonProperty("feedname")]
        public string? FeedName { get; set; }

        /// <summary>
        /// The numeric feed type.
        /// </summary>
        [JsonProperty("feed_type")]
        public int FeedType { get; set; }

        /// <summary>
        /// The Steam app ID.
        /// </summary>
        [JsonProperty("appid")]
        public int AppId { get; set; }

        /// <summary>
        /// The tags of the item, for example "patchnotes", or null if it has none.
        /// </summary>
        [JsonProperty("tags")]
        public string[]? Tags { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="NewsItem"/>.
        /// </summary>
        public NewsItem()
        {
        }
    }
}
