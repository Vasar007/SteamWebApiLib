using Newtonsoft.Json;

namespace SteamWebApiLib.Models.Common
{
    /// <summary>
    /// A genre assigned to an app.
    /// </summary>
    public class Genre
    {
        /// <summary>
        /// The genre ID.
        /// </summary>
        [JsonProperty("id")]
        public int Id { get; set; }

        /// <summary>
        /// The localized genre label.
        /// </summary>
        [JsonProperty("description")]
        public string? Description { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="Genre"/>.
        /// </summary>
        public Genre()
        {
        }

        #region Object Overridden Methods

        /// <inheritdoc/>
        public override string? ToString() => Description ?? string.Empty;

        #endregion
    }

}
