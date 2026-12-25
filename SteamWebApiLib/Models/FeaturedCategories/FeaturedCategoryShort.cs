using Newtonsoft.Json;

namespace SteamWebApiLib.Models.FeaturedCategories
{
    /// <summary>
    /// A featured section that supplies only its identity and title.
    /// </summary>
    public class FeaturedCategoryShort
    {
        /// <summary>
        /// The category ID.
        /// </summary>
        [JsonProperty("id")]
        public string? Id { get; set; }

        /// <summary>
        /// The display name of the category.
        /// </summary>
        [JsonProperty("name")]
        public string? Name { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="FeaturedCategoryShort"/>.
        /// </summary>
        public FeaturedCategoryShort()
        {
        }

        #region Object Overridden Methods

        /// <inheritdoc/>
        public override string? ToString() => Name ?? string.Empty;

        #endregion
    }
}
