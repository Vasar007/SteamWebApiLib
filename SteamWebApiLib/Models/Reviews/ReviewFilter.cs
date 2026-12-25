namespace SteamWebApiLib.Models.Reviews
{
    /// <summary>
    /// The order in which Steam selects reviews.
    /// The values are the codes of <see href="https://partner.steamgames.com/doc/webapi/IUserReviewsService#EUserReviewsAppReviewsFilter">EUserReviewsAppReviewsFilter</see>.
    /// </summary>
    public enum ReviewFilter
    {
        /// <summary>
        /// Use the default review order.
        /// </summary>
        All,

        /// <summary>
        /// Select recent reviews.
        /// </summary>
        Recent,

        /// <summary>
        /// Select recently updated reviews.
        /// </summary>
        Updated,

        /// <summary>
        /// Select the reviews with the most funny votes first.
        /// </summary>
        Funny,
    }
}
