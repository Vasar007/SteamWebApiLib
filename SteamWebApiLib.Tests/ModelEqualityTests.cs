using System;
using System.Collections.Generic;
using SteamWebApiLib.Models.AppDetails;
using SteamWebApiLib.Models.Common;
using SteamWebApiLib.Models.FeaturedCategories;
using SteamWebApiLib.Models.PackageDetails;
using SteamWebApiLib.Tests.TestCases;
using Xunit;

namespace SteamWebApiLib.Tests
{
    public sealed class ModelEqualityTests
    {
        public ModelEqualityTests()
        {
        }

        [Theory]
        [ClassData(typeof(ModelEqualityCases))]
        public void HashSet_ModelsWithSameKey_KeepsOneOfThem(String name)
        {
            // Arrange.
            var (model, same, different) = ModelEqualityCases.Get(name);
            var set = new HashSet<Object> { model };

            // Act & Assert.
            Assert.False(set.Add(same));
            Assert.All(different, other => Assert.False(model.Equals(other)));
            Assert.All(different, other => Assert.True(set.Add(other)));
        }

        [Theory]
        [ClassData(typeof(ModelEqualityCases))]
        public void Equals_NullOrOtherType_ReturnsFalse(String name)
        {
            // Arrange.
            var (model, _, _) = ModelEqualityCases.Get(name);

            // Act & Assert.
            Assert.False(model.Equals(null));
            Assert.False(model.Equals(name));
        }

        [Fact]
        public void TypedEquals_Null_ReturnsFalse()
        {
            Assert.False(new SteamApp().Equals((SteamApp?)null));
            Assert.False(new SteamAppInfo().Equals((SteamAppInfo?)null));
            Assert.False(new FeaturedCategory().Equals((FeaturedCategory?)null));
            Assert.False(new PackageApp().Equals((PackageApp?)null));
            Assert.False(new PriceOverview().Equals((PriceOverview?)null));
        }
    }
}
