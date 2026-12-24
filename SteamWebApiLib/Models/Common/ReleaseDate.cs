using Newtonsoft.Json;

namespace SteamWebApiLib.Models.Common
{
    /// <summary>
    /// The release status and localized date text from the store.
    /// </summary>
    public class ReleaseDate
    {
        /// <summary>
        /// Whether the store lists the release as upcoming.
        /// </summary>
        [JsonProperty("coming_soon")]
        public bool ComingSoon { get; set; }

        /// <summary>
        /// The localized date text, which can describe a release window.
        /// </summary>
        [JsonProperty("date")]
        public string? Date { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="ReleaseDate"/>.
        /// </summary>
        public ReleaseDate()
        {
        }

        #region Object Overridden Methods

        /// <inheritdoc/>
        public override string ToString()
        {
            if (!string.IsNullOrWhiteSpace(Date)) return Date;

            return ComingSoon ? "Coming Soon" : string.Empty;
        }

        #endregion
    }
}
