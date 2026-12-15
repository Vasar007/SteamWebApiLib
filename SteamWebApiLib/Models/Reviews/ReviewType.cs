namespace SteamWebApiLib.Models.Reviews
{
    /// <summary>
    /// Selects reviews by the author's recommendation.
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
