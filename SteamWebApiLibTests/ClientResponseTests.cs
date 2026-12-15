using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SteamWebApiLib;
using SteamWebApiLib.Exceptions;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLibTests.Helpers.Stubs.Http;
using Xunit;

namespace SteamWebApiLibTests
{
    public sealed class ClientResponseTests
    {
        private const Int32 RequestedId = 42;

        public ClientResponseTests()
        {
        }

        #region GetSteamAppAsync Tests

        [Fact]
        public async Task GetSteamAppAsync_SelectsRequestedAppAfterAnotherApp()
        {
            // Arrange.
            const String body = @"{
                ""7"":{""success"":true,""data"":{""steam_appid"":7,""name"":""Other""}},
                ""$id"":{""success"":true,""data"":{""steam_appid"":$id,""name"":""Requested""}},
                ""meta"":2
            }";
            using (var client = CreateClient(body))
            {
                // Act.
                var app = await client.GetSteamAppAsync(RequestedId);

                // Assert.
                Assert.Equal(RequestedId, app.SteamAppId);
                Assert.Equal("Requested", app.Name);
            }
        }

        [Fact]
        public async Task GetSteamAppAsync_RejectsWrongIdInsideMatchingEntry()
        {
            // Arrange.
            const String body = @"{""$id"":{""success"":true,""data"":{""steam_appid"":7,""name"":""Other""}}}";

            // Act & Assert.
            await AssertBadReplyAsync(body, client => client.GetSteamAppAsync(RequestedId));
        }

        [Theory]
        [ClassData(typeof(InvalidDetails))]
        public async Task GetSteamAppAsync_RejectsIncompleteReply(String body)
        {
            // Arrange, Act & Assert.
            await AssertBadReplyAsync(body, client => client.GetSteamAppAsync(RequestedId));
        }

        #endregion

        #region GetPackageInfoAsync Tests

        [Fact]
        public async Task GetPackageInfoAsync_SelectsRequestedPackageAfterAnotherPackage()
        {
            // Arrange.
            const String body = @"{
                ""7"":{""success"":true,""data"":{""name"":""Other""}},
                ""$id"":{""success"":true,""data"":{""name"":""Requested""}}
            }";
            using (var client = CreateClient(body))
            {
                // Act.
                var package = await client.GetPackageInfoAsync(RequestedId);

                // Assert.
                Assert.Equal(RequestedId, package.SteamPackageId);
                Assert.Equal("Requested", package.Name);
            }
        }

        [Theory]
        [ClassData(typeof(InvalidDetails))]
        public async Task GetPackageInfoAsync_RejectsIncompleteReply(String body)
        {
            // Arrange, Act & Assert.
            await AssertBadReplyAsync(body, client => client.GetPackageInfoAsync(RequestedId));
        }

        #endregion

        #region GetAppNewsAsync Tests

        [Fact]
        public async Task GetAppNewsAsync_ValidatesTheSubmittedAppId()
        {
            var request = new GetNewsRequest(RequestedId);
            var handler = new StubHttpMessageHandler(message =>
            {
                request.AppId = 7;
                return StubHttpMessageHandler.Json(SteamResponses.WithId(SteamResponses.News, RequestedId));
            });

            using (var client = new SteamApiClient(null, handler))
            {
                var news = await client.GetAppNewsAsync(request);

                Assert.Equal(RequestedId, news.AppId);
                Assert.Equal(1, handler.CallCount);
            }
        }

        [Fact]
        public async Task GetAppNewsAsync_ReadsEmptyNewsAfterMetadata()
        {
            // Arrange.
            const String body = @"{""meta"":{},""appnews"":{""appid"":$id,""newsitems"":[]}}";
            using (var client = CreateClient(body))
            {
                // Act.
                var news = await client.GetAppNewsAsync(new GetNewsRequest(RequestedId));

                // Assert.
                Assert.Equal(RequestedId, news.AppId);
                Assert.Empty(news.NewsItems);
            }
        }

        [Theory]
        [ClassData(typeof(InvalidNews))]
        public async Task GetAppNewsAsync_RejectsMissingOrMismatchedNews(String body)
        {
            // Arrange, Act & Assert.
            await AssertBadReplyAsync(body, client => client.GetAppNewsAsync(new GetNewsRequest(RequestedId)));
        }

        #endregion

        #region GetReviewsAsync Tests

        [Theory]
        [ClassData(typeof(InvalidReviews))]
        public async Task GetReviewsAsync_RequiresSuccessAndReviews(String body)
        {
            // Arrange, Act & Assert.
            await AssertBadReplyAsync(body, client => client.GetReviewsAsync(new GetReviewsRequest(RequestedId)));
        }

        #endregion

        #region Featured Requests

        [Fact]
        public async Task GetFeaturedAppsAsync_RejectsMissingStatus()
        {
            // Arrange, Act & Assert.
            await AssertBadReplyAsync("{}", client => client.GetFeaturedAppsAsync());
            await AssertBadReplyAsync(@"{""status"":1}", client => client.GetFeaturedAppsAsync());
        }

        [Fact]
        public async Task GetFeaturedCategoriesAsync_RejectsMissingStatus()
        {
            // Arrange, Act & Assert.
            await AssertBadReplyAsync("{}", client => client.GetFeaturedCategoriesAsync());
            await AssertBadReplyAsync(@"{""status"":1}", client => client.GetFeaturedCategoriesAsync());
        }

        #endregion

        #region Helper Methods

        private static SteamApiClient CreateClient(String template)
        {
            var body = SteamResponses.WithId(template, RequestedId);
            var handler = new StubHttpMessageHandler(request => StubHttpMessageHandler.Json(body));
            return new SteamApiClient(null, handler);
        }

        private static async Task AssertBadReplyAsync(String body, Func<SteamApiClient, Task> send)
        {
            using (var client = CreateClient(body))
            {
                await Assert.ThrowsAsync<SteamApiBadRequestException>(() => send(client));
            }
        }

        #endregion

        public sealed class InvalidDetails : List<Object[]>
        {
            public InvalidDetails()
            {
                Add(new Object[] { @"{""7"":{""success"":true,""data"":{""steam_appid"":$id,""name"":""Other""}}}" });
                Add(new Object[] { @"{""$id"":{""data"":{""steam_appid"":$id,""name"":""Requested""}}}" });
                Add(new Object[] { @"{""$id"":{""success"":true}}" });
                Add(new Object[] { @"{""$id"":{""success"":true,""data"":null}}" });
                Add(new Object[] { @"{""$id"":{""success"":false,""data"":[]}}" });
                Add(new Object[] { @"{""$id"":{""success"":2,""data"":{""steam_appid"":$id}}}" });
            }
        }

        public sealed class InvalidNews : List<Object[]>
        {
            public InvalidNews()
            {
                Add(new Object[] { @"{""other"":{""appid"":$id,""newsitems"":[]}}" });
                Add(new Object[] { @"{""appnews"":{""appid"":7,""newsitems"":[]}}" });
                Add(new Object[] { @"{""appnews"":{""appid"":$id}}" });
            }
        }

        public sealed class InvalidReviews : List<Object[]>
        {
            public InvalidReviews()
            {
                Add(new Object[] { @"{""reviews"":[]}" });
                Add(new Object[] { @"{""success"":1}" });
            }
        }
    }
}
