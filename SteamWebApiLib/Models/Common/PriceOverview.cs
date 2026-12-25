using System;
using Newtonsoft.Json;

namespace SteamWebApiLib.Models.Common
{
    /// <summary>
    /// Store prices in currency units. A final price of zero is a valid amount.
    /// </summary>
    public class PriceOverview : IEquatable<PriceOverview>
    {
        /// <summary>
        /// The currency code for these prices.
        /// </summary>
        [JsonProperty("currency")]
        public string? Currency { get; set; }

        /// <summary>
        /// The price before discounts in currency units.
        /// </summary>
        [JsonProperty("initial")]
        [JsonConverter(typeof(SteamPriceStringConverter))]
        public double Initial { get; set; }

        /// <summary>
        /// The required price after discounts in currency units.
        /// </summary>
        [JsonProperty("final", Required = Required.Always, DefaultValueHandling = DefaultValueHandling.Include)]
        [JsonConverter(typeof(SteamPriceStringConverter))]
        public double Final { get; set; }

        /// <summary>
        /// The discount as a percentage of the original price.
        /// </summary>
        [JsonProperty("discount_percent")]
        public int DiscountPercent { get; set; }

        /// <summary>
        /// The price for individual items in currency units.
        /// </summary>
        [JsonProperty("individual", NullValueHandling = NullValueHandling.Ignore)]
        [JsonConverter(typeof(SteamPriceStringConverter))]
        public double Individual { get; set; }

        /// <summary>
        /// The price before discounts as store text. Steam sends an empty text for a price without a discount.
        /// </summary>
        [JsonProperty("initial_formatted")]
        public string? InitialFormatted { get; set; }

        /// <summary>
        /// The price after discounts as store text, for example "19,99€".
        /// </summary>
        [JsonProperty("final_formatted")]
        public string? FinalFormatted { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="PriceOverview"/>.
        /// </summary>
        public PriceOverview()
        {
        }

        #region IEquatable<PriceOverview> Implementation

        /// <summary>
        /// Compares the currency and both the initial and final prices.
        /// </summary>
        public bool Equals(PriceOverview? other)
        {
            if (other is null) return false;

            if (Final == other.Final && Currency == other.Currency && Initial == other.Initial)
            {
                return true;
            }

            return false;
        }

        #endregion

        #region Object Overridden Methods

        /// <inheritdoc/>
        public override bool Equals(Object? obj)
        {
            if (obj is null) return false;

            if (!(obj is PriceOverview personObj)) return false;

            return Equals(personObj);
        }

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Final, Initial, Currency);

        /// <summary>
        /// Returns the final price in the current culture, then the currency code if it is known.
        /// </summary>
        public override string ToString()
        {
            return string.IsNullOrWhiteSpace(Currency) ? Final.ToString() : Final.ToString() + " " + Currency;
        }

        #endregion
    }
}
