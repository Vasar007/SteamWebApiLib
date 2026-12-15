using SteamWebApiLib.Models.Reviews;

namespace SteamWebApiLib.Models.Requests
{
    /// <summary>
    /// Options for a page of app reviews.
    /// </summary>
    public class GetReviewsRequest
    {
        /// <summary>
        /// The order in which Steam selects reviews.
        /// </summary>
        public ReviewFilter Filter { get; set; }

        /// <summary>
        /// The Steam language filter. The default value requests all languages.
        /// </summary>
        public string Language { get; set; } = "all";

        /// <summary>
        /// The review window in days.
        /// </summary>
        public int? DayRange { get; set; }

        /// <summary>
        /// The starting offset for requests without a cursor.
        /// </summary>
        public int? StartOffset { get; set; }

        /// <summary>
        /// Use "*" for the first page, then pass <see cref="ReviewsResponse.Cursor"/> from the previous page.
        /// A nonblank cursor takes precedence over <see cref="StartOffset"/>.
        /// </summary>
        public string? Cursor { get; set; }

        /// <summary>
        /// The recommendation filter.
        /// </summary>
        public ReviewType ReviewType { get; set; }

        /// <summary>
        /// The filter for how each reviewer obtained the app.
        /// </summary>
        public ReviewPurchaseType PurchaseType { get; set; }

        /// <summary>
        /// The Steam app ID.
        /// </summary>
        public int AppId { get; set; }


        /// <summary>
        /// Requests reviews for the specified app ID.
        /// </summary>
        public GetReviewsRequest(int appId)
        {
            AppId = appId;
        }
    }
}
