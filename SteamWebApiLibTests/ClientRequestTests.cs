using System;
using System.Linq;
using System.Threading.Tasks;
using SteamWebApiLib;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Models.Reviews;
using SteamWebApiLibTests.Helpers;
using SteamWebApiLibTests.Helpers.Stubs.Http;
using SteamWebApiLibTests.TestCases;
using Xunit;

namespace SteamWebApiLibTests
{
    public sealed class ClientRequestTests
    {
        private const Int32 AppId = 42;
        private const String Store = SteamClientFixture.StoreUrl;
        private static readonly String NewsUrl = $"https://api.steampowered.com/ISteamNews/GetNewsForApp/v0002/?format=json&appid={AppId}";
        private static readonly String ReviewsUrl = $"{Store}/appreviews/{AppId}?json=1&filter=all";
        private const String PurchaseFilter = "&language=all&review_type=all&purchase_type=";
        private const String DefaultFilters = PurchaseFilter + "all";
        private static readonly String PackageUrl = $"{Store}/api/packagedetails?packageids={AppId}";

        public ClientRequestTests()
        {
        }

        #region GetReviewsAsync Tests

        [Theory]
        [ClassData(typeof(ReviewPurchaseTypeCases))]
        public async Task GetReviewsAsync_PurchaseType_SendsSteamCode(ReviewPurchaseType purchaseType, String code)
        {
            // Arrange.
            var url = ReviewsUrl + PurchaseFilter + code;
            var request = new GetReviewsRequest(AppId) { PurchaseType = purchaseType };
            using (var fixture = SteamClientFixture.ForResponse(url, SteamResponses.Reviews))
            {
                // Act.
                await fixture.Client.GetReviewsAsync(request);

                // Assert.
                Assert.Equal(1, fixture.CallCount);
            }
        }

        [Fact]
        public async Task GetReviewsAsync_ReservedCharactersInLanguage_EscapesValueAndKeepsFilters()
        {
            // Arrange.
            var url = ReviewsUrl + "&language=english%23extra%26x%3D1&review_type=positive&purchase_type=all";
            var request = new GetReviewsRequest(AppId)
            {
                Language = "english#extra&x=1",
                ReviewType = ReviewType.Positive,
            };
            using (var fixture = SteamClientFixture.ForResponse(url, SteamResponses.Reviews))
            {
                // Act.
                await fixture.Client.GetReviewsAsync(request);

                // Assert.
                Assert.Equal(1, fixture.CallCount);
            }
        }

        [Fact]
        public async Task GetReviewsAsync_DayRangeSet_SendsRequestedDays()
        {
            // Arrange.
            const Int32 days = 14;
            var request = new GetReviewsRequest(AppId) { DayRange = days };
            var url = ReviewsUrl + DefaultFilters + "&day_range=" + days;
            using (var fixture = SteamClientFixture.ForResponse(url, SteamResponses.Reviews))
            {
                // Act.
                await fixture.Client.GetReviewsAsync(request);

                // Assert.
                Assert.Equal(1, fixture.CallCount);
            }
        }

        [Fact]
        public async Task GetReviewsAsync_ReturnedCursor_ReplacesOffsetWithEscapedCursor()
        {
            // Arrange.
            const Int32 offset = 20;
            const String cursor = "a+b/=";
            var firstUrl = ReviewsUrl + DefaultFilters + "&start_offset=" + offset;
            var nextUrl = ReviewsUrl + DefaultFilters + "&cursor=a%2Bb%2F%3D";
            var request = new GetReviewsRequest(AppId) { StartOffset = offset };
            using (var fixture = RequestClients.ReviewPages(firstUrl, nextUrl, cursor))
            {
                // Act.
                var first = await fixture.Client.GetReviewsAsync(request);
                request.Cursor = first.Cursor;
                await fixture.Client.GetReviewsAsync(request);

                // Assert.
                Assert.Equal(cursor, first.Cursor);
                Assert.NotNull(first.Reviews);
                Assert.Empty(first.Reviews);
                Assert.Equal(2, fixture.CallCount);
            }
        }

        [Fact]
        public async Task GetReviewsAsync_SupportedLanguageCodes_MapsReviewLanguages()
        {
            // Arrange.
            const String page = @"{""success"":1,""reviews"":[
                {""language"":""latam""},{""language"":""vietnamese""},{""language"":""indonesian""}
            ]}";
            var request = new GetReviewsRequest(AppId);
            using (var fixture = SteamClientFixture.ForResponse(ReviewsUrl + DefaultFilters, page))
            {
                // Act.
                var result = await fixture.Client.GetReviewsAsync(request);

                // Assert.
                Assert.Equal(1, fixture.CallCount);
                var expected = new[] { "Latam", "Vietnamese", "Indonesian" };
                Assert.NotNull(result.Reviews);
                Assert.Equal(expected, result.Reviews.Select(review => review.Language.ToString()));
            }
        }

        #endregion

        #region GetAppNewsAsync Tests

        [Fact]
        public async Task GetAppNewsAsync_EndDateWithOffset_SendsUnixTimeAndCountWithoutLength()
        {
            // Arrange.
            const Int32 count = 7;
            var request = new GetNewsRequest(AppId)
            {
                Count = count,
                EndDate = new DateTimeOffset(2021, 1, 1, 2, 0, 5, TimeSpan.FromHours(2)),
            };
            var url = NewsUrl + $"&count={count}&enddate=1609459205";
            using (var fixture = RequestClients.WithDefaults(url, SteamResponses.News, AppId))
            {
                // Act.
                var news = await fixture.Client.GetAppNewsAsync(request);

                // Assert.
                Assert.Equal(1, fixture.CallCount);
                Assert.NotNull(news.NewsItems);
                Assert.Equal(SteamResponses.NewsTitle, Assert.Single(news.NewsItems).Title);
            }
        }

        [Theory]
        [ClassData(typeof(NewsLengthCases))]
        public async Task GetAppNewsAsync_ExplicitMaxLength_SendsLengthAndCount(Int32 length)
        {
            // Arrange.
            const Int32 count = 1;
            var url = NewsUrl + $"&count={count}&maxlength={length}";
            var request = new GetNewsRequest(AppId) { Count = count, MaxLength = length };
            using (var fixture = RequestClients.WithDefaults(url, SteamResponses.News, AppId))
            {
                // Act.
                await fixture.Client.GetAppNewsAsync(request);

                // Assert.
                Assert.Equal(1, fixture.CallCount);
            }
        }

        #endregion

        #region Store Requests

        [Fact]
        public async Task StoreRequests_DefaultOverloads_OmitCountryAndLanguage()
        {
            // Arrange.
            using (var packages = SteamClientFixture.ForResponse(PackageUrl, SteamResponses.Package, AppId))
            using (var featured = SteamClientFixture.ForResponse(Store + "/api/featured", SteamResponses.FeaturedApps))
            {
                // Act.
                await packages.Client.GetPackageInfoAsync(AppId);
                await featured.Client.GetFeaturedAppsAsync();

                // Assert.
                Assert.Equal(1, packages.CallCount);
                Assert.Equal(1, featured.CallCount);
            }
        }

        [Fact]
        public async Task StoreRequests_CountryOnly_SendCountryWithoutLanguage()
        {
            // Arrange.
            const CountryCode country = CountryCode.Czechia;
            const String query = "cc=CZ";

            var appUrl = $"{Store}/api/appdetails?appids={AppId}&{query}";
            var featuredUrl = $"{Store}/api/featured?{query}";
            var categoriesUrl = $"{Store}/api/featuredcategories?{query}";
            using (var apps = SteamClientFixture.ForResponse(appUrl, SteamResponses.AppDetails, AppId))
            using (var packages = SteamClientFixture.ForResponse(PackageUrl + "&" + query, SteamResponses.Package, AppId))
            using (var featured = SteamClientFixture.ForResponse(featuredUrl, SteamResponses.FeaturedApps))
            using (var categories = SteamClientFixture.ForResponse(categoriesUrl, SteamResponses.FeaturedCategories))
            {
                // Act.
                await apps.Client.GetSteamAppAsync(AppId, country);
                await packages.Client.GetPackageInfoAsync(AppId, country);
                await featured.Client.GetFeaturedAppsAsync(country);
                await categories.Client.GetFeaturedCategoriesAsync(country);

                // Assert.
                Assert.Equal(1, apps.CallCount);
                Assert.Equal(1, packages.CallCount);
                Assert.Equal(1, featured.CallCount);
                Assert.Equal(1, categories.CallCount);
            }
        }

        [Theory]
        [ClassData(typeof(CountryCodeCases))]
        public async Task GetFeaturedAppsAsync_EachCountry_SendsIsoCode(CountryCode country, String code)
        {
            // Arrange.
            using (var fixture = SteamClientFixture.ForResponse($"{Store}/api/featured?cc={code}", SteamResponses.FeaturedApps))
            {
                // Act.
                await fixture.Client.GetFeaturedAppsAsync(country);

                // Assert.
                Assert.Equal(1, fixture.CallCount);
            }
        }

        [Fact]
        public async Task GetSteamAppAsync_DefaultStore_UsesHttps()
        {
            // Arrange.
            var url = $"https://store.steampowered.com/api/appdetails?appids={AppId}";
            using (var fixture = RequestClients.WithDefaults(url, SteamResponses.AppDetails, AppId))
            {
                // Act.
                await fixture.Client.GetSteamAppAsync(AppId);

                // Assert.
                Assert.Equal(1, fixture.CallCount);
            }
        }

        [Fact]
        public async Task StoreRequests_TurkishCulture_SendItalianLanguageCode()
        {
            // Arrange.
            const CountryCode country = CountryCode.Unknown;
            const Language language = Language.Italian;
            using (var fixture = RequestClients.StorePages(AppId, out var queries))
            using (new CultureScope("tr-TR"))
            {
                // Act.
                await fixture.Client.GetSteamAppAsync(AppId, country, language);
                await fixture.Client.GetPackageInfoAsync(AppId, country, language);
                await fixture.Client.GetFeaturedAppsAsync(country, language);
                await fixture.Client.GetFeaturedCategoriesAsync(country, language);

                // Assert.
                Assert.Equal(4, fixture.CallCount);
                Assert.Equal(4, queries.Count);
                Assert.All(queries, query => Assert.Contains("l=italian", query.Split('&')));
            }
        }

        #endregion
    }
}
