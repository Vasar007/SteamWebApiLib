using System.Linq;
using Newtonsoft.Json;

namespace SteamWebApiLib.Models.Common
{
    /// <summary>
    /// Platforms that the store lists for an app or package.
    /// </summary>
    public class Platforms
    {
        /// <summary>
        /// Whether Windows is supported.
        /// </summary>
        [JsonProperty("windows")]
        public bool Windows { get; set; }

        /// <summary>
        /// Whether macOS is supported.
        /// </summary>
        [JsonProperty("mac")]
        public bool Mac { get; set; }

        /// <summary>
        /// Whether Linux is supported.
        /// </summary>
        [JsonProperty("linux")]
        public bool Linux { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="Platforms"/>.
        /// </summary>
        public Platforms()
        {
        }

        #region Object Overridden Methods

        /// <inheritdoc/>
        public override string ToString() => string.Join(
            ",",
            new[] { Windows ? "Windows" : null, Linux ? "Linux" : null, Mac ? "Mac" : null }.Where(name => name != null)
        );

        #endregion
    }

}
