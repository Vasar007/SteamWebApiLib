using System;
using System.Threading.Tasks;
using SteamWebApiLib;
using SteamWebApiLib.Exceptions;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLibTests.Helpers.Stubs.Http;
using SteamWebApiLibTests.TestCases;
using Xunit;

namespace SteamWebApiLibTests
{
    public sealed class ClientResponseTests
    {
        private const Int32 RequestedId = 42;
        private const String RequestedName = "Requested";
        private const String Store = "https://store.steampowered.com";
        private static readonly String AppUrl = $"{Store}/api/appdetails?appids={RequestedId}";
        private static readonly String PackageUrl = $"{Store}/api/packagedetails?packageids={RequestedId}";
        private static readonly String NewsUrl =
            $"https://api.steampowered.com/ISteamNews/GetNewsForApp/v0002/?format=json&appid={RequestedId}";
        private static readonly String ReviewsUrl =
            $"{Store}/appreviews/{RequestedId}?json=1&filter=all&language=all&review_type=all&purchase_type=all";

        public ClientResponseTests()
        {
        }

        #region GetSteamAppAsync Tests

        [Fact]
        public async Task GetSteamAppAsync_MultipleEntries_ReturnsRequestedApp()
        {
            // Arrange.
            const String body = @"{
                ""7"":{""success"":true,""data"":{""steam_appid"":7,""name"":""Other""}},
                ""$id"":{""success"":true,""data"":{""steam_appid"":$id,""name"":""$name""}},
                ""meta"":2
            }";
            var handler = CreateHandler(AppUrl, body);
            using (var client = new SteamApiClient(null, handler))
            {
                // Act.
                var app = await client.GetSteamAppAsync(RequestedId);

                // Assert.
                Assert.Equal(1, handler.CallCount);
                Assert.Equal(RequestedId, app.SteamAppId);
                Assert.Equal(RequestedName, app.Name);
            }
        }

        [Fact]
        public async Task GetSteamAppAsync_WrongIdInMatchingEntry_ThrowsBadRequest()
        {
            // Arrange.
            const String body = @"{""$id"":{""success"":true,""data"":{""steam_appid"":7,""name"":""Other""}}}";

            // Act & Assert.
            await AssertBadReplyAsync(AppUrl, body, client => client.GetSteamAppAsync(RequestedId));
        }

        [Theory]
        [ClassData(typeof(InvalidDetailsCases))]
        public async Task GetSteamAppAsync_InvalidDetails_ThrowsBadRequest(String problem)
        {
            // Arrange.
            var body = InvalidDetailsCases.GetBody(problem);

            // Act & Assert.
            await AssertBadReplyAsync(AppUrl, body, client => client.GetSteamAppAsync(RequestedId));
        }

        #endregion

        #region GetPackageInfoAsync Tests

        [Fact]
        public async Task GetPackageInfoAsync_MultipleEntries_ReturnsRequestedPackage()
        {
            // Arrange.
            const String body = @"{
                ""7"":{""success"":true,""data"":{""name"":""Other""}},
                ""$id"":{""success"":true,""data"":{""name"":""$name""}}
            }";
            var handler = CreateHandler(PackageUrl, body);
            using (var client = new SteamApiClient(null, handler))
            {
                // Act.
                var package = await client.GetPackageInfoAsync(RequestedId);

                // Assert.
                Assert.Equal(1, handler.CallCount);
                Assert.Equal(RequestedId, package.SteamPackageId);
                Assert.Equal(RequestedName, package.Name);
            }
        }

        [Theory]
        [ClassData(typeof(InvalidDetailsCases))]
        public async Task GetPackageInfoAsync_InvalidDetails_ThrowsBadRequest(String problem)
        {
            // Arrange.
            var body = InvalidDetailsCases.GetBody(problem);

            // Act & Assert.
            await AssertBadReplyAsync(PackageUrl, body, client => client.GetPackageInfoAsync(RequestedId));
        }

        #endregion

        #region GetAppNewsAsync Tests

        [Fact]
        public async Task GetAppNewsAsync_RequestChangesInFlight_ValidatesOriginalAppId()
        {
            // Arrange.
            var request = new GetNewsRequest(RequestedId);
            var body = SteamResponses.WithId(SteamResponses.News, RequestedId);
            var handler = new StubHttpMessageHandler(message =>
            {
                StubHttpMessageHandler.AssertUrl(NewsUrl, message);
                request.AppId = 7;
                return StubHttpMessageHandler.Json(body);
            });

            using (var client = new SteamApiClient(null, handler))
            {
                // Act.
                var news = await client.GetAppNewsAsync(request);

                // Assert.
                Assert.Equal(RequestedId, news.AppId);
                Assert.Equal(1, handler.CallCount);
            }
        }

        [Fact]
        public async Task GetAppNewsAsync_EmptyNewsAfterMetadata_ReturnsEmptyList()
        {
            // Arrange.
            const String body = @"{""meta"":{},""appnews"":{""appid"":$id,""newsitems"":[]}}";
            var request = new GetNewsRequest(RequestedId);
            var handler = CreateHandler(NewsUrl, body);
            using (var client = new SteamApiClient(null, handler))
            {
                // Act.
                var news = await client.GetAppNewsAsync(request);

                // Assert.
                Assert.Equal(RequestedId, news.AppId);
                Assert.Equal(1, handler.CallCount);
                Assert.Empty(news.NewsItems);
            }
        }

        [Theory]
        [ClassData(typeof(InvalidNewsCases))]
        public async Task GetAppNewsAsync_MissingOrMismatchedNews_ThrowsBadRequest(String problem)
        {
            // Arrange.
            var body = InvalidNewsCases.GetBody(problem);
            var request = new GetNewsRequest(RequestedId);

            // Act & Assert.
            await AssertBadReplyAsync(NewsUrl, body, client => client.GetAppNewsAsync(request));
        }

        #endregion

        #region GetReviewsAsync Tests

        [Theory]
        [ClassData(typeof(InvalidReviewsCases))]
        public async Task GetReviewsAsync_MissingSuccessOrReviews_ThrowsBadRequest(String problem)
        {
            // Arrange.
            var body = InvalidReviewsCases.GetBody(problem);
            var request = new GetReviewsRequest(RequestedId);

            // Act & Assert.
            await AssertBadReplyAsync(ReviewsUrl, body, client => client.GetReviewsAsync(request));
        }

        #endregion

        #region Featured Requests

        [Fact]
        public async Task GetFeaturedAppsAsync_MissingStatusOrData_ThrowsBadRequest()
        {
            // Arrange, Act & Assert.
            await AssertInvalidFeaturedRepliesAsync(Store + "/api/featured", client => client.GetFeaturedAppsAsync());
        }

        [Fact]
        public async Task GetFeaturedCategoriesAsync_MissingStatusOrData_ThrowsBadRequest()
        {
            // Arrange, Act & Assert.
            await AssertInvalidFeaturedRepliesAsync(
                Store + "/api/featuredcategories",
                client => client.GetFeaturedCategoriesAsync()
            );
        }

        #endregion

        #region Helper Methods

        private static StubHttpMessageHandler CreateHandler(String url, String template)
        {
            var body = SteamResponses.WithId(template, RequestedId).Replace("$name", RequestedName);
            return new StubHttpMessageHandler(url, body);
        }

        private static async Task AssertBadReplyAsync(String url, String body, Func<SteamApiClient, Task> send)
        {
            var handler = CreateHandler(url, body);
            using (var client = new SteamApiClient(null, handler))
            {
                await Assert.ThrowsAsync<SteamApiBadRequestException>(() => send(client));
                Assert.Equal(1, handler.CallCount);
            }
        }

        private static async Task AssertInvalidFeaturedRepliesAsync(String url, Func<SteamApiClient, Task> send)
        {
            const String missingStatus = "{}";
            const String missingData = @"{""status"":1}";
            await AssertBadReplyAsync(url, missingStatus, send);
            await AssertBadReplyAsync(url, missingData, send);
        }

        #endregion
    }
}
