namespace SteamWebApiLib.Models.Reviews
{
    /// <summary>
    /// Selects reviews by how the author obtained the app.
    /// </summary>
    public enum ReviewPurchaseType
    {
        /// <summary>
        /// Include all purchase sources.
        /// </summary>
        All,

        /// <summary>
        /// Include purchases outside Steam.
        /// </summary>
        NonSteamPurchase,

        /// <summary>
        /// Include purchases on Steam.
        /// </summary>
        SteamPurchase
    }
}
