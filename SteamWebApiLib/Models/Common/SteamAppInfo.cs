using System;
using Newtonsoft.Json;

namespace SteamWebApiLib.Models.Common
{
    /// <summary>
    /// An item in a featured list, with its platform and price information.
    /// </summary>
    public class SteamAppInfo : IEquatable<SteamAppInfo>
    {
        /// <summary>
        /// The store item ID.
        /// </summary>
        [JsonProperty("id")]
        public int Id { get; set; }

        /// <summary>
        /// The numeric store item type.
        /// </summary>
        [JsonProperty("type")]
        public int Type { get; set; }

        /// <summary>
        /// The display name of the store item.
        /// </summary>
        [JsonProperty("name")]
        public string? Name { get; set; }

        /// <summary>
        /// Whether a discount applies.
        /// </summary>
        [JsonProperty("discounted")]
        public bool Discounted { get; set; }

        /// <summary>
        /// The discount as a percentage of the original price.
        /// </summary>
        [JsonProperty("discount_percent")]
        public int DiscountPercent { get; set; }

        /// <summary>
        /// The price before discounts in currency units.
        /// </summary>
        [JsonProperty("original_price")]
        [JsonConverter(typeof(SteamPriceStringConverter))]
        public double? OriginalPrice { get; set; }

        /// <summary>
        /// The price after discounts in currency units.
        /// </summary>
        [JsonProperty("final_price")]
        [JsonConverter(typeof(SteamPriceStringConverter))]
        public double? FinalPrice { get; set; }

        /// <summary>
        /// The currency code for these prices.
        /// </summary>
        [JsonProperty("currency")]
        public string? Currency { get; set; }

        /// <summary>
        /// The URL of the large promotional image.
        /// </summary>
        [JsonProperty("large_capsule_image")]
        public string? LargeCapsuleImage { get; set; }

        /// <summary>
        /// The URL of the small promotional image.
        /// </summary>
        [JsonProperty("small_capsule_image")]
        public string? SmallCapsuleImage { get; set; }

        /// <summary>
        /// Whether the item is available on Windows.
        /// </summary>
        [JsonProperty("windows_available")]
        public bool WindowsAvailable { get; set; }

        /// <summary>
        /// Whether the item is available on macOS.
        /// </summary>
        [JsonProperty("mac_available")]
        public bool MacAvailable { get; set; }

        /// <summary>
        /// Whether the item is available on Linux.
        /// </summary>
        [JsonProperty("linux_available")]
        public bool LinuxAvailable { get; set; }

        /// <summary>
        /// Whether the item offers video streaming.
        /// </summary>
        [JsonProperty("streamingvideo_available")]
        public bool StreamingvideoAvailable { get; set; }

        /// <summary>
        /// The header image URL.
        /// </summary>
        [JsonProperty("header_image")]
        public string? HeaderImage { get; set; }

        /// <summary>
        /// The time when the discount ends, in UTC.
        /// </summary>
        [JsonProperty("discount_expiration", NullValueHandling = NullValueHandling.Ignore)]
        [JsonConverter(typeof(EpochToDateTimeConverter))]
        public DateTime? DiscountExpiration { get; set; }

        /// <summary>
        /// The level of controller support.
        /// </summary>
        [JsonProperty("controller_support", NullValueHandling = NullValueHandling.Ignore)]
        [JsonConverter(typeof(ControllerSupportConverter))]
        public ControllerSupport? ControllerSupport { get; set; }

        /// <summary>
        /// The headline of the promotion.
        /// </summary>
        [JsonProperty("headline", NullValueHandling = NullValueHandling.Ignore)]
        public string? Headline { get; set; }

        /// <summary>
        /// The package that Steam offers for purchase.
        /// </summary>
        [JsonProperty("purchase_package", NullValueHandling = NullValueHandling.Ignore)]
        public string? PurchasePackage { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="SteamAppInfo"/>.
        /// </summary>
        public SteamAppInfo()
        {
        }

        #region IEquatable<SteamAppInfo> Implementation

        /// <summary>
        /// Compares the store item ID and type.
        /// </summary>
        public bool Equals(SteamAppInfo? other)
        {
            if (other is null) return false;

            if (Id == other.Id && Type == other.Type) return true;

            return false;
        }

        #endregion

        #region Object Overridden Methods

        /// <inheritdoc/>
        public override bool Equals(Object? obj)
        {
            if (obj is null) return false;

            if (!(obj is SteamAppInfo personObj)) return false;

            return Equals(personObj);
        }

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Id, Type);

        /// <inheritdoc/>
        public override string? ToString() => Name ?? string.Empty;

        #endregion
    }
}
