using SteamWebApiLib.Models.Reviews;

namespace SteamWebApiLib.Models.Requests
{
    public class GetReviewsRequest
    {
        public ReviewFilter Filter { get; set; }

        public string Language { get; set; } = "all";

        public int? DayRange { get; set; }

        public int? StartOffset { get; set; }

        /// <summary>
        /// Use "*" for the first page, then pass <see cref="ReviewsResponse.Cursor"/> from the previous page.
        /// A nonblank cursor takes precedence over <see cref="StartOffset"/>.
        /// </summary>
        public string Cursor { get; set; }

        public ReviewType ReviewType { get; set; }

        public ReviewPurchaseType PurchaseType { get; set; }

        public int AppId { get; set; }


        public GetReviewsRequest(int appId)
        {
            AppId = appId;
        }
    }
}
