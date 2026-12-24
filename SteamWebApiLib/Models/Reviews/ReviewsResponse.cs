using System.Collections.Generic;
using Newtonsoft.Json;

namespace SteamWebApiLib.Models.Reviews
{
    /// <summary>
    /// A page of reviews and its continuation cursor.
    /// </summary>
    public class ReviewsResponse
    {
        /// <summary>
        /// Pass this value to the next request to continue the query.
        /// </summary>
        [JsonProperty("cursor")]
        public string? Cursor { get; set; }

        /// <summary>
        /// The counts and rating for this query. Steam sends the rating and totals only with the
        /// first page and only for <see cref="ReviewType.All"/>.
        /// </summary>
        [JsonProperty("query_summary")]
        public ReviewQuerySummary? QuerySummary { get; set; }

        /// <summary>
        /// Reviews on this page.
        /// </summary>
        [JsonProperty("reviews")]
        public IList<Review>? Reviews { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="ReviewsResponse"/>.
        /// </summary>
        public ReviewsResponse()
        {
        }
    }
}
