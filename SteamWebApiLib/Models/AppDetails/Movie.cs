using System.Collections.Generic;
using Newtonsoft.Json;

namespace SteamWebApiLib.Models.AppDetails
{
    /// <summary>
    /// A video on the store page.
    /// </summary>
    public class Movie
    {
        /// <summary>
        /// The movie ID.
        /// </summary>
        [JsonProperty("id")]
        public int Id { get; set; }

        /// <summary>
        /// The display name of the movie.
        /// </summary>
        [JsonProperty("name")]
        public string? Name { get; set; }

        /// <summary>
        /// The preview image URL.
        /// </summary>
        [JsonProperty("thumbnail")]
        public string? Thumbnail { get; set; }

        /// <summary>
        /// WebM video URLs by resolution.
        /// </summary>
        [JsonProperty("webm")]
        public IReadOnlyDictionary<string, string>? Webm { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// Whether Steam highlights the video.
        /// </summary>
        [JsonProperty("highlight")]
        public bool Highlight { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="Movie"/>.
        /// </summary>
        public Movie()
        {
        }

        #region Object Overridden Methods

        /// <inheritdoc/>
        public override string? ToString() => Name;

        #endregion
    }

}
