namespace SteamWebApiLib.Models.Reviews
{
    /// <summary>
    /// Selects reviews by the author's recommendation.
    /// The values are the codes of <see href="https://partner.steamgames.com/doc/webapi/IUserReviewsService#EUserReviewsReviewType">EUserReviewsReviewType</see>.
    /// </summary>
    public enum ReviewType
    {
        /// <summary>
        /// Include positive and negative reviews.
        /// </summary>
        All,

        /// <summary>
        /// Include recommendations.
        /// </summary>
        Positive,

        /// <summary>
        /// Include negative reviews.
        /// </summary>
        Negative
    }
}
