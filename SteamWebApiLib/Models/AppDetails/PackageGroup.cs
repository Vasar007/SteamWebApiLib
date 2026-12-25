using Newtonsoft.Json;

namespace SteamWebApiLib.Models.AppDetails
{

    /// <summary>
    /// A group of purchase options on the store page.
    /// </summary>
    public class PackageGroup
    {
        /// <summary>
        /// The display name of the package group.
        /// </summary>
        [JsonProperty("name")]
        public string? Name { get; set; }

        /// <summary>
        /// The display title.
        /// </summary>
        [JsonProperty("title")]
        public string? Title { get; set; }

        /// <summary>
        /// The description on the store page.
        /// </summary>
        [JsonProperty("description")]
        public string? Description { get; set; }

        /// <summary>
        /// The prompt to select a package.
        /// </summary>
        [JsonProperty("selection_text")]
        public string? SelectionText { get; set; }

        /// <summary>
        /// The savings label.
        /// </summary>
        [JsonProperty("save_text")]
        public string? SaveText { get; set; }

        /// <summary>
        /// The store layout code for this group.
        /// </summary>
        [JsonProperty("display_type")]
        public long DisplayType { get; set; }

        /// <summary>
        /// The recurring subscription flag as supplied by Steam.
        /// </summary>
        [JsonProperty("is_recurring_subscription")]
        public string? IsRecurringSubscription { get; set; }

        /// <summary>
        /// Purchase options in this group.
        /// </summary>
        [JsonProperty("subs")]
        public Sub[]? Subs { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="PackageGroup"/>.
        /// </summary>
        public PackageGroup()
        {
        }

        #region Object Overridden Methods

        /// <inheritdoc/>
        public override string? ToString() => Name ?? string.Empty;

        #endregion
    }
}
