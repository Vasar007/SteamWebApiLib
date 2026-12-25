using System;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using SteamWebApiLib;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Models.Reviews;
using SteamWebApiLib.Tests.Helpers;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;
using SteamWebApiLib.Tests.TestCases;
using Xunit;

namespace SteamWebApiLib.Tests
{
    public sealed class ClientRequestTests
    {
        private const Int32 AppId = 42;
        private const String Store = SteamClientFixture.StoreUrl;
        private static readonly String NewsUrl = $"https://api.steampowered.com/ISteamNews/GetNewsForApp/v0002/?format=json&appid={AppId}";
        private static readonly String PackageUrl = $"{Store}/api/packagedetails?packageids={AppId}";

        public ClientRequestTests()
        {
        }

        #region GetReviewsAsync Tests

        [Theory]
        [ClassData(typeof(ReviewInputCases))]
        public async Task GetReviewsAsync_RequestOptions_SendsServiceInput(TestCase<ReviewInput> testCase)
        {
            // Arrange.
            var review = testCase.Value;
            using (var fixture = new ReviewsFixture(SteamResponses.Reviews))
            {
                // Act.
                await fixture.Client.GetReviewsAsync(review.Request);

                // Assert.
                Assert.Equal(JToken.Parse(review.Input), Assert.Single(fixture.Inputs), JToken.EqualityComparer);
            }
        }

        [Fact]
        public async Task GetReviewsAsync_OffsetWithoutCursor_FailsBeforeSending()
        {
            // Arrange.
#pragma warning disable CS0618 // The test covers the obsolete offset.
            var request = new GetReviewsRequest(AppId) { StartOffset = 20 };
#pragma warning restore CS0618
            using (var fixture = new ReviewsFixture())
            {
                // Act & Assert.
                await Assert.ThrowsAsync<NotSupportedException>(() => fixture.Client.GetReviewsAsync(request));
                Assert.Empty(fixture.Inputs);
            }
        }

        [Fact]
        public async Task GetReviewsAsync_ReturnedCursor_ContinuesUntilThePageWithoutReviews()
        {
            // Arrange.
            const String cursor = "a+b/=";
            const String firstPage = @"{""response"":{""query_summary"":{""num_reviews"":1},""reviews"":[{}],""cursor"":""" + cursor + @"""}}";
            const String lastPage = @"{""response"":{""query_summary"":{""num_reviews"":0},""cursor"":""*""}}";
            var request = new GetReviewsRequest(AppId) { Filter = ReviewFilter.Recent };
            using (var fixture = new ReviewsFixture(firstPage, lastPage))
            {
                // Act.
                var first = await fixture.Client.GetReviewsAsync(request);
                request.Cursor = first.Cursor;
                var last = await fixture.Client.GetReviewsAsync(request);

                // Assert.
                Assert.NotNull(first.Reviews);
                Assert.Single(first.Reviews);
                Assert.Equal(new[] { 1, 1 }, fixture.Inputs.Select(input => input.Value<Int32>("filter")));
                Assert.Equal(cursor, fixture.Inputs[1].Value<String>("cursor"));
                Assert.NotNull(last.Reviews);
                Assert.Empty(last.Reviews);
            }
        }

        [Fact]
        public async Task GetReviewsAsync_SupportedLanguageCodes_MapsReviewLanguages()
        {
            // Arrange.
            const String page = @"{""response"":{""reviews"":[
                {""language"":""latam""},{""language"":""vietnamese""},{""language"":""indonesian""}
            ]}}";
            using (var fixture = new ReviewsFixture(page))
            {
                // Act.
                var result = await fixture.Client.GetReviewsAsync(new GetReviewsRequest(AppId));

                // Assert.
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
        public async Task GetAppNewsAsync_ExplicitMaxLength_SendsLengthAndCount(TestCase<Int32> testCase)
        {
            // Arrange.
            var length = testCase.Value;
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

        [Fact]
        public async Task GetAppNewsAsync_SwedishCulture_SendsAsciiMinus()
        {
            // Arrange.
            var request = new GetNewsRequest(AppId) { Count = -1 };
            using (var fixture = RequestClients.WithDefaults(NewsUrl + "&count=-1", SteamResponses.News, AppId))
            using (new CultureScope("sv-SE"))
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
        public async Task GetFeaturedAppsAsync_EachCountry_SendsIsoCode(TestCase<CountryIsoCode> testCase)
        {
            // Arrange.
            var country = testCase.Value;
            using (var fixture = SteamClientFixture.ForResponse($"{Store}/api/featured?cc={country.Code}", SteamResponses.FeaturedApps))
            {
                // Act.
                await fixture.Client.GetFeaturedAppsAsync(country.Country);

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

        [Theory]
        [ClassData(typeof(TextRouteCases))]
        public async Task Requests_BasePathEndsWithSlash_KeepThePathAndSendSingleSlash(TestCase<TextRoute> testCase)
        {
            // Arrange.
            var route = testCase.Value;
            var body = route.GetBody("Game");
            using (var fixture = RequestClients.WithBasePath("/proxy/", body, out var addresses))
            {
                // Act.
                await route.ReadTextAsync(fixture.Client);

                // Assert.
                Assert.Equal(route.GetAddress("/proxy"), Assert.Single(addresses));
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
