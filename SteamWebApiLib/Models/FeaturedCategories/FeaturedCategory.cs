using Newtonsoft.Json;
using SteamWebApiLib.Models.Common;
using System;

namespace SteamWebApiLib.Models.FeaturedCategories
{
    /// <summary>
    /// A featured section and its store items.
    /// </summary>
    public class FeaturedCategory : IEquatable<FeaturedCategory>
    {
        /// <summary>
        /// The category ID.
        /// </summary>
        [JsonProperty("id")]
        public string? Id { get; set; }

        /// <summary>
        /// The display name of the category.
        /// </summary>
        [JsonProperty("name")]
        public string? Name { get; set; }

        /// <summary>
        /// Items in display order.
        /// </summary>
        [JsonProperty("items")]
        public SteamAppInfo?[]? Items { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="FeaturedCategory"/>.
        /// </summary>
        public FeaturedCategory()
        {
        }

        #region IEquatable<FeaturedCategory> Implementation

        /// <summary>
        /// Compares the category IDs.
        /// </summary>
        public bool Equals(FeaturedCategory? other)
        {
            if (other is null) return false;

            if (Id == other.Id) return true;

            return false;
        }

        #endregion

        #region Object Overridden Methods

        /// <inheritdoc/>
        public override bool Equals(Object? obj)
        {
            if (obj is null) return false;

            if (!(obj is FeaturedCategory personObj)) return false;

            return Equals(personObj);
        }

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Id);

        /// <inheritdoc/>
        public override string? ToString() => Name ?? string.Empty;

        #endregion
    }
}
