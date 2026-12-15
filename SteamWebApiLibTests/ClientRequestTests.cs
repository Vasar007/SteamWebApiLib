using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using SteamWebApiLib;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Models.Reviews;
using SteamWebApiLibTests.Helpers.Stubs.Http;
using SteamWebApiLibTests.TestCases;
using Xunit;

namespace SteamWebApiLibTests
{
    public sealed class ClientRequestTests
    {
        private const Int32 AppId = 42;
        private const String Store = "https://store.invalid";
        private static readonly String NewsUrl = $"https://api.steampowered.com/ISteamNews/GetNewsForApp/v0002/?format=json&appid={AppId}";
        private static readonly String ReviewsUrl = $"{Store}/appreviews/{AppId}?json=1&filter=all";
        private const String PurchaseFilter = "&language=all&review_type=all&purchase_type=";
        private const String DefaultFilters = PurchaseFilter + "all";
        private static readonly String PackageUrl = $"{Store}/api/packagedetails?packageids={AppId}";

        private static readonly String NewsBody = SteamResponses.WithId(SteamResponses.News, AppId);
        private static readonly String AppBody = SteamResponses.WithId(SteamResponses.AppDetails, AppId);
        private static readonly String PackageBody = SteamResponses.WithId(SteamResponses.Package, AppId);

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

            // Act & Assert.
            await AssertRequestAsync(url, SteamResponses.Reviews, client => client.GetReviewsAsync(request));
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

            // Act & Assert.
            await AssertRequestAsync(url, SteamResponses.Reviews, client => client.GetReviewsAsync(request));
        }

        [Fact]
        public async Task GetReviewsAsync_DayRangeSet_SendsRequestedDays()
        {
            // Arrange.
            const Int32 days = 14;
            var request = new GetReviewsRequest(AppId) { DayRange = days };
            var url = ReviewsUrl + DefaultFilters + "&day_range=" + days;

            // Act & Assert.
            await AssertRequestAsync(url, SteamResponses.Reviews, client => client.GetReviewsAsync(request));
        }

        [Fact]
        public async Task GetReviewsAsync_ReturnedCursor_ReplacesOffsetWithEscapedCursor()
        {
            // Arrange.
            const Int32 offset = 20;
            const String cursor = "a+b/=";
            const String page = @"{""success"":1,""reviews"":[],""cursor"":""" + cursor + @"""}";
            var urls = new Queue<String>(new[]
            {
                ReviewsUrl + DefaultFilters + "&start_offset=" + offset,
                ReviewsUrl + DefaultFilters + "&cursor=a%2Bb%2F%3D",
            });
            var handler = new StubHttpMessageHandler(message =>
            {
                StubHttpMessageHandler.AssertUrl(urls.Dequeue(), message);
                return StubHttpMessageHandler.Json(page);
            });
            var request = new GetReviewsRequest(AppId) { StartOffset = offset };
            using (var client = CreateClient(handler))
            {
                // Act.
                var first = await client.GetReviewsAsync(request);
                request.Cursor = first.Cursor;
                await client.GetReviewsAsync(request);

                // Assert.
                Assert.Equal(cursor, first.Cursor);
                Assert.Empty(first.Reviews);
                Assert.Empty(urls);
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
            var handler = new StubHttpMessageHandler(ReviewsUrl + DefaultFilters, page);
            using (var client = CreateClient(handler))
            {
                // Act.
                var result = await client.GetReviewsAsync(request);

                // Assert.
                Assert.Equal(1, handler.CallCount);
                var expected = new[] { "Latam", "Vietnamese", "Indonesian" };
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
            var handler = new StubHttpMessageHandler(url, NewsBody);
            using (var client = new SteamApiClient(null, handler))
            {
                // Act.
                var news = await client.GetAppNewsAsync(request);

                // Assert.
                Assert.Equal(1, handler.CallCount);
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

            // Act & Assert.
            await AssertRequestAsync(url, NewsBody, client => client.GetAppNewsAsync(request));
        }

        #endregion

        #region Store Requests

        [Fact]
        public async Task StoreRequests_DefaultOverloads_OmitCountryAndLanguage()
        {
            // Arrange, Act & Assert.
            await AssertRequestAsync(PackageUrl, PackageBody, client => client.GetPackageInfoAsync(AppId));
            await AssertRequestAsync(
                Store + "/api/featured",
                SteamResponses.FeaturedApps,
                client => client.GetFeaturedAppsAsync()
            );
        }

        [Fact]
        public async Task StoreRequests_CountryOnly_SendCountryWithoutLanguage()
        {
            // Arrange.
            const CountryCode country = CountryCode.Czechia;
            const String query = "cc=CZ";

            // Act & Assert.
            await AssertRequestAsync(
                $"{Store}/api/appdetails?appids={AppId}&{query}",
                AppBody,
                client => client.GetSteamAppAsync(AppId, country)
            );
            await AssertRequestAsync(
                PackageUrl + "&" + query,
                PackageBody,
                client => client.GetPackageInfoAsync(AppId, country)
            );
            await AssertRequestAsync(
                $"{Store}/api/featured?{query}",
                SteamResponses.FeaturedApps,
                client => client.GetFeaturedAppsAsync(country)
            );
            await AssertRequestAsync(
                $"{Store}/api/featuredcategories?{query}",
                SteamResponses.FeaturedCategories,
                client => client.GetFeaturedCategoriesAsync(country)
            );
        }

        [Fact]
        public async Task GetSteamAppAsync_DefaultStore_UsesHttps()
        {
            // Arrange.
            var url = $"https://store.steampowered.com/api/appdetails?appids={AppId}";
            var handler = new StubHttpMessageHandler(url, AppBody);
            using (var client = new SteamApiClient(null, handler))
            {
                // Act.
                await client.GetSteamAppAsync(AppId);

                // Assert.
                Assert.Equal(1, handler.CallCount);
            }
        }

        [Fact]
        public async Task StoreRequests_TurkishCulture_SendItalianLanguageCode()
        {
            // Arrange.
            const CountryCode country = CountryCode.Unknown;
            const Language language = Language.Italian;
            var bodies = new Queue<String>(new[]
            {
                AppBody,
                PackageBody,
                SteamResponses.FeaturedApps,
                SteamResponses.FeaturedCategories,
            });
            var queries = new List<String>();
            var handler = new StubHttpMessageHandler(message =>
            {
                queries.Add(message.RequestUri.Query.TrimStart('?'));
                return StubHttpMessageHandler.Json(bodies.Dequeue());
            });
            var original = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
                using (var client = CreateClient(handler))
                {
                    // Act.
                    await client.GetSteamAppAsync(AppId, country, language);
                    await client.GetPackageInfoAsync(AppId, country, language);
                    await client.GetFeaturedAppsAsync(country, language);
                    await client.GetFeaturedCategoriesAsync(country, language);
                }
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }

            // Assert.
            Assert.Equal(4, handler.CallCount);
            Assert.Empty(bodies);
            Assert.All(queries, query => Assert.Contains("l=italian", query.Split('&')));
        }

        #endregion

        #region Helper Methods

        private static SteamApiClient CreateClient(StubHttpMessageHandler handler)
        {
            return new SteamApiClient(new SteamApiConfig { SteamStoreBaseUrl = Store }, handler);
        }

        private static async Task AssertRequestAsync(String url, String body, Func<SteamApiClient, Task> send)
        {
            var handler = new StubHttpMessageHandler(url, body);
            using (var client = CreateClient(handler))
            {
                await send(client);
                Assert.Equal(1, handler.CallCount);
            }
        }

        #endregion
    }
}
