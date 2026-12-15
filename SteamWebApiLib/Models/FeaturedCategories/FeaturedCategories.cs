using Newtonsoft.Json;

namespace SteamWebApiLib.Models.FeaturedCategories
{
    /// <summary>
    /// Store sections for the selected region and language.
    /// </summary>
    public class FeaturedCategories
    {
        /// <summary>
        /// Current store offers.
        /// </summary>
        [JsonProperty("specials")]
        public StoreSpecials? Specials { get; set; }

        /// <summary>
        /// The section for upcoming releases.
        /// </summary>
        [JsonProperty("coming_soon")]
        public FeaturedCategory? ComingSoon { get; set; }

        /// <summary>
        /// The section for best sellers.
        /// </summary>
        [JsonProperty("top_sellers")]
        public FeaturedCategory? TopSellers { get; set; }

        /// <summary>
        /// The section for recent releases.
        /// </summary>
        [JsonProperty("new_releases")]
        public FeaturedCategory? NewReleases { get; set; }

        /// <summary>
        /// The section for browsing by genre.
        /// </summary>
        [JsonProperty("genres")]
        public FeaturedCategoryShort? Genres { get; set; }

        /// <summary>
        /// The section for the trailer slideshow.
        /// </summary>
        [JsonProperty("trailerslideshow")]
        public FeaturedCategoryShort? TrailerSlideshow { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="FeaturedCategories"/>.
        /// </summary>
        public FeaturedCategories()
        {
        }
    }
}
