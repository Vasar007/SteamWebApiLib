using Newtonsoft.Json;

namespace SteamWebApiLib.Models.AppDetails
{
    /// <summary>
    /// Achievement count and highlights from the store page.
    /// </summary>
    public class Achievements
    {
        /// <summary>
        /// The number of achievements for this app.
        /// </summary>
        [JsonProperty("total")]
        public long Total { get; set; }

        /// <summary>
        /// Achievements that Steam chose to display.
        /// </summary>
        [JsonProperty("highlighted")]
        public Highlighted[]? Highlighted { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="Achievements"/>.
        /// </summary>
        public Achievements()
        {
        }
    }
}
