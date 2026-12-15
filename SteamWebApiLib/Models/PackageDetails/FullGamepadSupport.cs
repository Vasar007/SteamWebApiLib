using Newtonsoft.Json;

namespace SteamWebApiLib.Models.PackageDetails
{
    /// <summary>
    /// Controller information for a package.
    /// </summary>
    public class FullGamepadSupport
    {
        /// <summary>
        /// Whether the package supports full gamepad input.
        /// </summary>
        [JsonProperty("full_gamepad")]
        public bool FullGamepad { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="FullGamepadSupport"/>.
        /// </summary>
        public FullGamepadSupport()
        {
        }

        #region Object Overridden Methods

        /// <inheritdoc/>
        public override string ToString() => FullGamepad.ToString();

        #endregion
    }
}
