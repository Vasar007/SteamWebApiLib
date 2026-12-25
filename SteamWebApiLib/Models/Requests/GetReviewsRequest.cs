using System;
using SteamWebApiLib.Models.Reviews;

namespace SteamWebApiLib.Models.Requests
{
    /// <summary>
    /// Options for a page of app reviews.
    /// Steam documents these options in <see href="https://partner.steamgames.com/doc/webapi/IUserReviewsService#GetAppReviews">GetAppReviews</see>.
    /// </summary>
    public class GetReviewsRequest
    {
        /// <summary>
        /// The order in which Steam selects reviews. To read all pages, use <see cref="ReviewFilter.Recent"/>
        /// or <see cref="ReviewFilter.Updated"/>. The default order never ends with an empty page.
        /// </summary>
        public ReviewFilter Filter { get; set; }

        /// <summary>
        /// The API language code of the reviews. The default value requests all languages.
        /// </summary>
        public string Language { get; set; } = "all";

        /// <summary>
        /// The review window from 1 to 365 days, or 0 for no limit. By default Steam searches 30 days.
        /// Steam uses it only with <see cref="ReviewFilter.All"/>. See <see href="https://partner.steamgames.com/doc/webapi/IUserReviewsService#GetAppReviews">day_range</see>.
        /// </summary>
        public int? DayRange { get; set; }

        /// <summary>
        /// The number of reviews to skip. Without a cursor, a request with a value other than zero fails.
        /// </summary>
        [Obsolete("Steam no longer supports a start offset. Use Cursor instead. The next major version removes this property.")]
        public int? StartOffset { get; set; }

        /// <summary>
        /// Use "*" for the first page, then pass <see cref="ReviewsResponse.Cursor"/> from the previous page.
        /// With a nonblank cursor, the request ignores <see cref="StartOffset"/>.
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
        /// The number of reviews on a page. By default Steam returns 20. The largest page has 100.
        /// See <see href="https://partner.steamgames.com/doc/webapi/IUserReviewsService#GetAppReviews">num_per_page</see>.
        /// </summary>
        public int? ReviewsPerPage { get; set; }

        /// <summary>
        /// Skip reviews from before this time.
        /// </summary>
        public DateTimeOffset? CreatedFrom { get; set; }

        /// <summary>
        /// Skip reviews from after this time.
        /// </summary>
        public DateTimeOffset? CreatedTo { get; set; }

        /// <summary>
        /// Include the reviews that Steam marks as off-topic activity. By default Steam leaves them out.
        /// </summary>
        public bool IncludeOffTopicActivity { get; set; }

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
