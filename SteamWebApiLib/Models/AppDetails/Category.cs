using Newtonsoft.Json;

namespace SteamWebApiLib.Models.AppDetails
{
    /// <summary>
    /// A store category assigned to an app.
    /// </summary>
    public class Category
    {
        /// <summary>
        /// The category ID.
        /// </summary>
        [JsonProperty("id")]
        public int Id { get; set; }

        /// <summary>
        /// The localized category label.
        /// </summary>
        [JsonProperty("description")]
        public string? Description { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="Category"/>.
        /// </summary>
        public Category()
        {
        }

        #region Object Overridden Methods

        /// <inheritdoc/>
        public override string? ToString() => Description ?? string.Empty;

        #endregion
    }
}
