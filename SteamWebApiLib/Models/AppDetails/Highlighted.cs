using Newtonsoft.Json;

namespace SteamWebApiLib.Models.AppDetails
{
    /// <summary>
    /// An achievement that Steam highlights on the store page.
    /// </summary>
    public class Highlighted
    {
        /// <summary>
        /// The display name of the achievement.
        /// </summary>
        [JsonProperty("name")]
        public string? Name { get; set; }

        /// <summary>
        /// The URL of the achievement image.
        /// </summary>
        [JsonProperty("path")]
        public string? Path { get; set; }

        /// <summary>
        /// Creates a new instance of <see cref="Highlighted"/>.
        /// </summary>
        public Highlighted()
        {
        }

        #region Object Overridden Methods

        /// <inheritdoc/>
        public override string? ToString() => Name;

        #endregion
    }
}
