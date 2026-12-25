using Newtonsoft.Json;
using SteamWebApiLib.Models.Common;

namespace SteamWebApiLib.Models.FeaturedCategories
{
    /// <summary>
    /// The section for current store offers.
    /// </summary>
    public class StoreSpecials
    {
        /// <summary>
        /// The section ID.
        /// </summary>
        [JsonProperty("id")]
        public string? Id { get; set; }

        /// <summary>
        /// The display name of the section.
        /// </summary>
        [JsonProperty("name")]
        public string? Name { get; set; }

        /// <summary>
        /// Items in display order.
        /// </summary>
        [JsonProperty("items")]
        public SteamAppInfo?[]? Items { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="StoreSpecials"/>.
        /// </summary>
        public StoreSpecials()
        {
        }

        #region Object Overridden Methods

        /// <inheritdoc/>
        public override string? ToString() => Name ?? string.Empty;

        #endregion
    }
}
