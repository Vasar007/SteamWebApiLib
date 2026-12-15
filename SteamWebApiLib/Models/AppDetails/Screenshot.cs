using Newtonsoft.Json;

namespace SteamWebApiLib.Models.AppDetails
{

    /// <summary>
    /// One store screenshot and its thumbnail.
    /// </summary>
    public class Screenshot
    {
        /// <summary>
        /// The screenshot ID.
        /// </summary>
        [JsonProperty("id")]
        public int Id { get; set; }

        /// <summary>
        /// The thumbnail URL.
        /// </summary>
        [JsonProperty("path_thumbnail")]
        public string? PathThumbnail { get; set; }

        /// <summary>
        /// The URL of the full image.
        /// </summary>
        [JsonProperty("path_full")]
        public string? PathFull { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="Screenshot"/>.
        /// </summary>
        public Screenshot()
        {
        }
    }
}
