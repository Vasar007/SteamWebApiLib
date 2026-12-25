using System;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using SteamWebApiLib.Models.BriefInfo;
using SteamWebApiLib.Models.Common;
using SteamWebApiLib.Models.Featured;
using SteamWebApiLib.Models.FeaturedCategories;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;
using SteamWebApiLib.Tests.TestCases;
using Xunit;

namespace SteamWebApiLib.Tests
{
    public sealed class ResponseCollectionTests
    {
        private const String FeaturedItems = @"[null,{""id"":42}]";

        public ResponseCollectionTests()
        {
        }

        [Fact]
        public void Catalog_MissingAppsAndNullAppsDifferFromAnEmptyArray()
        {
            var missing = JsonConvert.DeserializeObject<SteamAppBriefInfoList>("{}");
            var absent = JsonConvert.DeserializeObject<SteamAppBriefInfoList>(@"{""apps"":null}");
            var empty = JsonConvert.DeserializeObject<SteamAppBriefInfoList>(@"{""apps"":[]}");

            Assert.NotNull(missing);
            Assert.Null(missing.Apps);
            Assert.NotNull(absent);
            Assert.Null(absent.Apps);
            Assert.NotNull(empty);
            Assert.NotNull(empty.Apps);
            Assert.Empty(empty.Apps);
        }

        [Fact]
        public void Catalog_OnlyExplicitNullClearsAnExistingList()
        {
            var original = new[] { new SteamAppBriefInfo { AppId = 42 } };
            var catalog = new SteamAppBriefInfoList { Apps = original };

            JsonConvert.PopulateObject("{}", catalog);
            Assert.Same(original, catalog.Apps);

            JsonConvert.PopulateObject(@"{""apps"":null}", catalog);
            Assert.Null(catalog.Apps);
        }

        [Theory]
        [ClassData(typeof(FeaturedFieldCases))]
        public void FeaturedApps_AllowsNullEntriesInJsonAndInThePublicContract(TestCase<FeaturedField> testCase)
        {
            var field = testCase.Value;
            var json = $@"{{""{field.Name}"":{FeaturedItems}}}";
            var featured = FeaturedApps.FromJson(json);

            Assert.NotNull(featured);
            AssertNullableEntries(featured, field.PropertyName);
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_PreservesNullWindowsEntries()
        {
            const String body = @"{""status"":1,""featured_win"":" + FeaturedItems + "}";
            using var fixture = SteamClientFixture.ForResponse(SteamClientFixture.StoreUrl + "/api/featured", body);

            var featured = await fixture.Client.GetFeaturedAppsAsync();

            Assert.Equal(1, fixture.CallCount);
            AssertNullableEntries(featured, nameof(FeaturedApps.FeaturedWin));
        }

        [Fact]
        public async Task GetFeaturedCategoriesAsync_PreservesNullEntriesInCategoriesAndSpecials()
        {
            const String section = @"{""items"":" + FeaturedItems + "}";
            const String body = @"{""status"":1,""top_sellers"":" + section + @",""specials"":" + section + "}";
            using var fixture = SteamClientFixture.ForResponse(
                SteamClientFixture.StoreUrl + "/api/featuredcategories",
                body
            );

            var categories = await fixture.Client.GetFeaturedCategoriesAsync();

            Assert.Equal(1, fixture.CallCount);
            Assert.NotNull(categories.TopSellers);
            Assert.NotNull(categories.Specials);
            AssertNullableEntries(categories.TopSellers, nameof(FeaturedCategory.Items));
            AssertNullableEntries(categories.Specials, nameof(StoreSpecials.Items));
        }

        private static void AssertNullableEntries(Object section, String propertyName)
        {
            var property = section.GetType().GetProperty(propertyName);
            Assert.NotNull(property);
            var items = Assert.IsType<SteamAppInfo?[]>(property.GetValue(section));
            Assert.Equal(2, items.Length);
            Assert.Null(items[0]);
            Assert.Equal(42, items[1]?.Id);

            var contract = new NullabilityInfoContext().Create(property);
            Assert.Equal(NullabilityState.Nullable, contract.ReadState);
            Assert.Equal(NullabilityState.Nullable, contract.ElementType?.ReadState);
        }

    }
}
