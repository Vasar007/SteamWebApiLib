namespace SteamWebApiLib.Models.Reviews
{
    /// <summary>
    /// The order in which Steam selects reviews.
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
        Updated
    }
}
