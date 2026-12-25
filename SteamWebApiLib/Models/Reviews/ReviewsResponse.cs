using System.Collections.Generic;
using Newtonsoft.Json;

namespace SteamWebApiLib.Models.Reviews
{
    /// <summary>
    /// A page of reviews and its continuation cursor.
    /// Steam documents the fields in <see href="https://partner.steamgames.com/doc/webapi/IUserReviewsService#GetAppReviews">GetAppReviews</see>.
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
        /// The number of reviews that match the whole query.
        /// </summary>
        [JsonProperty("total_matching")]
        public long TotalMatching { get; set; }

        /// <summary>
        /// The days that Steam searched, or 0 for no limit. Steam sends it only with <see cref="ReviewFilter.All"/>.
        /// </summary>
        [JsonProperty("day_range_used")]
        public int? DayRangeUsed { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="ReviewsResponse"/>.
        /// </summary>
        public ReviewsResponse()
        {
        }
    }
}
