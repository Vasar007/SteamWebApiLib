using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using SteamWebApiLib;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Models.Reviews;
using SteamWebApiLibTests.Helpers.Stubs.Http;
using Xunit;

namespace SteamWebApiLibTests
{
    public sealed class ClientRequestTests
    {
        private const Int32 AppId = 42;
        private const String Store = "https://store.invalid";
        private static readonly String NewsUrl = $"https://api.steampowered.com/ISteamNews/GetNewsForApp/v0002/?format=json&appid={AppId}";
        private static readonly String ReviewsUrl = $"{Store}/appreviews/{AppId}?json=1&filter=all";
        private const String DefaultFilters = "&language=all&review_type=all&purchase_type=all";

        public ClientRequestTests()
        {
        }

        #region GetReviewsAsync Tests

        [Theory]
        [ClassData(typeof(PurchaseFilters))]
        public async Task GetReviewsAsync_SendsSteamPurchaseCode(ReviewPurchaseType purchaseType, String code)
        {
            // Arrange.
            var url = ReviewsUrl + "&language=all&review_type=all&purchase_type=" + code;
            var request = new GetReviewsRequest(AppId) { PurchaseType = purchaseType };

            // Act & Assert.
            await AssertRequestAsync(url, SteamResponses.Reviews, client => client.GetReviewsAsync(request));
        }

        [Fact]
        public async Task GetReviewsAsync_EscapesLanguageWithoutLosingLaterFilters()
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
        public async Task GetReviewsAsync_SendsTheRequestedDayRange()
        {
            const Int32 days = 14;
            var request = new GetReviewsRequest(AppId) { DayRange = days };
            var url = ReviewsUrl + DefaultFilters + "&day_range=" + days;

            await AssertRequestAsync(url, SteamResponses.Reviews, client => client.GetReviewsAsync(request));
        }

        [Fact]
        public async Task GetReviewsAsync_UsesOffsetUntilTheCallerSuppliesTheReturnedCursor()
        {
            // Arrange.
            const String cursor = "a+b/=";
            const String page = @"{""success"":1,""reviews"":[],""cursor"":""" + cursor + @"""}";
            var urls = new Queue<String>(new[]
            {
                ReviewsUrl + DefaultFilters + "&start_offset=20",
                ReviewsUrl + DefaultFilters + "&cursor=a%2Bb%2F%3D",
            });
            var handler = new StubHttpMessageHandler(message =>
            {
                StubHttpMessageHandler.AssertUrl(urls.Dequeue(), message);
                return StubHttpMessageHandler.Json(page);
            });
            var request = new GetReviewsRequest(AppId) { StartOffset = 20 };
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
        public async Task GetReviewsAsync_MapsSupportedSteamLanguages()
        {
            // Arrange.
            const String page = @"{""success"":1,""reviews"":[
                {""language"":""latam""},{""language"":""vietnamese""},{""language"":""indonesian""}
            ]}";
            var handler = new StubHttpMessageHandler(ReviewsUrl + DefaultFilters, page);
            using (var client = CreateClient(handler))
            {
                // Act.
                var result = await client.GetReviewsAsync(new GetReviewsRequest(AppId));

                // Assert.
                var expected = new[] { "Latam", "Vietnamese", "Indonesian" };
                Assert.Equal(expected, result.Reviews.Select(review => review.Language.ToString()));
            }
        }

        #endregion

        #region GetAppNewsAsync Tests

        [Fact]
        public async Task GetAppNewsAsync_SendsCountAndUnixEndDateWithoutLength()
        {
            // Arrange.
            const Int32 count = 7;
            var request = new GetNewsRequest(AppId)
            {
                Count = count,
                EndDate = new DateTimeOffset(2021, 1, 1, 2, 0, 5, TimeSpan.FromHours(2)),
            };
            var url = NewsUrl + $"&count={count}&enddate=1609459205";
            var handler = new StubHttpMessageHandler(url, SteamResponses.WithId(SteamResponses.News, AppId));
            using (var client = new SteamApiClient(null, handler))
            {
                // Act.
                var news = await client.GetAppNewsAsync(request);

                // Assert.
                Assert.Equal(1, handler.CallCount);
                Assert.Equal("New map", Assert.Single(news.NewsItems).Title);
            }
        }

        [Theory]
        [ClassData(typeof(NewsLengths))]
        public async Task GetAppNewsAsync_IncludesExplicitLengthAlongsideCount(Int32 length)
        {
            // Arrange.
            var url = NewsUrl + $"&count=1&maxlength={length}";
            var request = new GetNewsRequest(AppId) { Count = 1, MaxLength = length };
            var body = SteamResponses.WithId(SteamResponses.News, AppId);

            // Act & Assert.
            await AssertRequestAsync(url, body, client => client.GetAppNewsAsync(request));
        }

        #endregion

        #region Store Requests

        [Fact]
        public async Task StoreRequests_DefaultOverloadsOmitCountryAndLanguage()
        {
            await AssertRequestAsync(
                $"{Store}/api/packagedetails?packageids={AppId}",
                SteamResponses.WithId(SteamResponses.Package, AppId),
                client => client.GetPackageInfoAsync(AppId)
            );
            await AssertRequestAsync(
                Store + "/api/featured",
                SteamResponses.FeaturedApps,
                client => client.GetFeaturedAppsAsync()
            );
        }

        [Fact]
        public async Task StoreRequests_CountryOnlyOverloadsSendCountryWithoutLanguage()
        {
            // Arrange.
            const CountryCode country = CountryCode.Czechia;
            const String query = "cc=CZ";

            // Act & Assert.
            await AssertRequestAsync(
                $"{Store}/api/appdetails?appids={AppId}&{query}",
                SteamResponses.WithId(SteamResponses.AppDetails, AppId),
                client => client.GetSteamAppAsync(AppId, country)
            );
            await AssertRequestAsync(
                $"{Store}/api/packagedetails?packageids={AppId}&{query}",
                SteamResponses.WithId(SteamResponses.Package, AppId),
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
        public async Task GetSteamAppAsync_DefaultStoreUsesHttps()
        {
            // Arrange.
            var url = $"https://store.steampowered.com/api/appdetails?appids={AppId}";
            var handler = new StubHttpMessageHandler(url, SteamResponses.WithId(SteamResponses.AppDetails, AppId));
            using (var client = new SteamApiClient(null, handler))
            {
                // Act.
                await client.GetSteamAppAsync(AppId);

                // Assert.
                Assert.Equal(1, handler.CallCount);
            }
        }

        [Fact]
        public async Task StoreRequests_UseItalianCodeUnderTurkishCulture()
        {
            // Arrange.
            var bodies = new Queue<String>(new[]
            {
                SteamResponses.WithId(SteamResponses.AppDetails, AppId),
                SteamResponses.WithId(SteamResponses.Package, AppId),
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
                    await client.GetSteamAppAsync(AppId, CountryCode.Unknown, Language.Italian);
                    await client.GetPackageInfoAsync(AppId, CountryCode.Unknown, Language.Italian);
                    await client.GetFeaturedAppsAsync(CountryCode.Unknown, Language.Italian);
                    await client.GetFeaturedCategoriesAsync(CountryCode.Unknown, Language.Italian);
                }
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }

            // Assert.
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

        public sealed class PurchaseFilters : List<Object[]>
        {
            public PurchaseFilters()
            {
                Add(new Object[] { ReviewPurchaseType.SteamPurchase, "steam" });
                Add(new Object[] { ReviewPurchaseType.NonSteamPurchase, "non_steam_purchase" });
            }
        }

        public sealed class NewsLengths : List<Object[]>
        {
            public NewsLengths()
            {
                Add(new Object[] { 0 });
                Add(new Object[] { 4 });
            }
        }
    }
}
