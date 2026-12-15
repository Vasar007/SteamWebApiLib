using Newtonsoft.Json;

namespace SteamWebApiLib.Models.AppDetails
{

    /// <summary>
    /// A purchase option in a package group.
    /// </summary>
    public class Sub
    {
        /// <summary>
        /// The ID of the package for this offer.
        /// </summary>
        [JsonProperty("packageid")]
        public int Packageid { get; set; }

        /// <summary>
        /// The savings label for the offer.
        /// </summary>
        [JsonProperty("percent_savings_text")]
        public string? PercentSavingsText { get; set; }

        /// <summary>
        /// The percentage saved.
        /// </summary>
        [JsonProperty("percent_savings")]
        public int PercentSavings { get; set; }

        /// <summary>
        /// The label for this purchase option.
        /// </summary>
        [JsonProperty("option_text")]
        public string? OptionText { get; set; }

        /// <summary>
        /// The description of the purchase option.
        /// </summary>
        [JsonProperty("option_description")]
        public string? OptionDescription { get; set; }

        /// <summary>
        /// The free license eligibility flag as supplied by Steam.
        /// </summary>
        [JsonProperty("can_get_free_license")]
        public string? CanGetFreeLicense { get; set; }

        /// <summary>
        /// Whether the license is free.
        /// </summary>
        [JsonProperty("is_free_license")]
        public bool IsFreeLicense { get; set; }

        /// <summary>
        /// The discounted price in cents.
        /// </summary>
        [JsonProperty("price_in_cents_with_discount")]
        public long PriceInCentsWithDiscount { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="Sub"/>.
        /// </summary>
        public Sub()
        {
        }
    }
}
