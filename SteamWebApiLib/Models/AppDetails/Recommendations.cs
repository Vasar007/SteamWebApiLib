using Newtonsoft.Json;

namespace SteamWebApiLib.Models.AppDetails
{
    /// <summary>
    /// Recommendation count from the store page.
    /// </summary>
    public class Recommendations
    {
        /// <summary>
        /// The number of recommendations reported by Steam.
        /// </summary>
        [JsonProperty("total")]
        public long Total { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="Recommendations"/>.
        /// </summary>
        public Recommendations()
        {
        }

        #region Object Overridden Methods

        /// <inheritdoc/>
        public override string ToString() => Total.ToString();

        #endregion
    }
}
