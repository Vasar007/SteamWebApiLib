using System;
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
        [Obsolete("Steam no longer sends WebM videos. Use the stream addresses in DashAv1, DashH264 or HlsH264 instead. The next major version removes this property.")]
        [JsonProperty("webm")]
        public IReadOnlyDictionary<string, string>? Webm { get; set; } = new Dictionary<string, string>();

        [JsonProperty("dash_av1")]
        internal string? DashAv1Internal { get; set; }

        /// <summary>
        /// The address of the DASH stream in AV1, or null if Steam sent no valid address.
        /// </summary>
        [JsonIgnore]
        public Uri? DashAv1
        {
            get => WebLink.Parse(DashAv1Internal);
            set => DashAv1Internal = value?.OriginalString;
        }

        [JsonProperty("dash_h264")]
        internal string? DashH264Internal { get; set; }

        /// <summary>
        /// The address of the DASH stream in H.264, or null if Steam sent no valid address.
        /// </summary>
        [JsonIgnore]
        public Uri? DashH264
        {
            get => WebLink.Parse(DashH264Internal);
            set => DashH264Internal = value?.OriginalString;
        }

        [JsonProperty("hls_h264")]
        internal string? HlsH264Internal { get; set; }

        /// <summary>
        /// The address of the HLS stream in H.264, or null if Steam sent no valid address.
        /// </summary>
        [JsonIgnore]
        public Uri? HlsH264
        {
            get => WebLink.Parse(HlsH264Internal);
            set => HlsH264Internal = value?.OriginalString;
        }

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
        public override string? ToString() => Name ?? string.Empty;

        #endregion
    }

}
