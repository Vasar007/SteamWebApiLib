using System;
using Newtonsoft.Json;

namespace SteamWebApiLib.Models.PackageDetails
{
    /// <summary>
    /// An app included in a package.
    /// </summary>
    public partial class PackageApp : IEquatable<PackageApp>
    {
        /// <summary>
        /// The app ID.
        /// </summary>
        [JsonProperty("id")]
        public int Id { get; set; }

        /// <summary>
        /// The display name of the app.
        /// </summary>
        [JsonProperty("name")]
        public string? Name { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="PackageApp"/>.
        /// </summary>
        public PackageApp()
        {
        }

        #region IEquatable<PackageApp> Implementation

        /// <summary>
        /// Compares the app IDs.
        /// </summary>
        public bool Equals(PackageApp? other)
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

            if (!(obj is PackageApp personObj)) return false;

            return Equals(personObj);
        }

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Id);

        /// <inheritdoc/>
        public override string? ToString() => Name ?? string.Empty;

        #endregion
    }
}
