namespace SteamWebApiLib.Models.Common
{
    /// <summary>
    /// The level of controller support advertised by Steam.
    /// </summary>
    public enum ControllerSupport
    {
        /// <summary>
        /// The app supports full controller input.
        /// </summary>
        Full,

        /// <summary>
        /// Some actions can require a keyboard or mouse.
        /// </summary>
        Partial
    }
}
