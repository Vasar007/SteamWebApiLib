using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SteamWebApiLib;
using SteamWebApiLib.Exceptions;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLibTests.Helpers.Stubs.Http;
using SteamWebApiLibTests.TestCases;
using Xunit;

namespace SteamWebApiLibTests
{
    public sealed class StoreCatalogTests
    {
        internal const String Origin = "https://api.steampowered.com";
        internal const String CatalogUrl = Origin + "/IStoreService/GetAppList/v1/" +
            "?include_games=true&include_dlc=true&include_software=true&include_videos=true&include_hardware=true";
        internal const String TestKey = "0123456789abcdef0123456789ABCDEF";
        internal const Int32 FirstAppId = 5;

        private const String KeyHeader = "x-webapi-key";
        private const String FirstAppName = "Hardware";
        private const String AccentedName = "Café";
        private static readonly String FirstPage = CreatePage(CreateApp(FirstAppId, FirstAppName), FirstAppId, more: true);

        public StoreCatalogTests()
        {
        }

        #region Constructor Tests

        [Fact]
        public void Constructor_DefaultClient_DisablesCatalogRedirects()
        {
            // Arrange & Act.
            using (var client = new SteamApiClient())
            {
                // Assert.
                var handler = Assert.IsType<HttpClientHandler>(client.CatalogHandler);
                Assert.False(handler.AllowAutoRedirect);
            }
        }

        #endregion

        #region GetAppListAsync Tests

        [Fact]
        public async Task GetAppListAsync_MiddlePageUnavailable_RetriesOnlyThatPage()
        {
            // Arrange.
            const Int32 gameId = 10;
            const Int32 dlcId = 20;
            const Int32 movieId = 30;
            const String game = "Game";
            const String dlc = "DLC";
            const String movie = "Movie";
            var middleApps = CreateApp(gameId, game) + "," + CreateApp(dlcId, dlc);
            var middlePage = CreatePage(middleApps, dlcId, more: true);
            var lastPage = CreatePage(CreateApp(movieId, movie), movieId, more: false);
            var middleUrl = CatalogUrl + "&last_appid=" + FirstAppId;
            var lastUrl = CatalogUrl + "&last_appid=" + dlcId;
            var responses = new Queue<HttpResponseMessage>(new[]
            {
                StubHttpMessageHandler.Json(FirstPage),
                new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
                StubHttpMessageHandler.Json(middlePage),
                StubHttpMessageHandler.Json(lastPage),
            });
            var requests = new List<HttpRequestMessage>();
            var handler = CreateRecordingHandler(requests, responses.Dequeue);

            using (var client = CreateClient(handler, origin: Origin + ":443/", retries: 1))
            {
                // Act.
                var catalog = await client.GetAppListAsync();

                // Assert.
                Assert.Equal(new[] { FirstAppId, gameId, dlcId, movieId }, catalog.Apps.Select(app => app.AppId));
                Assert.Equal(new[] { FirstAppName, game, dlc, movie }, catalog.Apps.Select(app => app.Name));
                Assert.Empty(responses);
                Assert.Equal(4, requests.Count);
                Assert.Equal(requests.Count, requests.Distinct().Count());
                AssertCatalogRequest(requests[0], CatalogUrl);
                AssertCatalogRequest(requests[1], middleUrl);
                AssertCatalogRequest(requests[2], middleUrl);
                AssertCatalogRequest(requests[3], lastUrl);
            }
        }

        [Fact]
        public async Task GetAppListAsync_FollowedByNewsAndStoreRequests_SendsKeyOnlyToCatalog()
        {
            // Arrange.
            const Int32 appId = 440;
            var bodies = new Queue<String>(new[]
            {
                SteamResponses.WithId(SteamResponses.News, appId),
                SteamResponses.FeaturedCategories,
            });
            var requests = new List<HttpRequestMessage>();
            var catalog = CreateRecordingHandler(requests, () => StubHttpMessageHandler.Json(SteamResponses.AppList));
            var other = CreateRecordingHandler(requests, () => StubHttpMessageHandler.Json(bodies.Dequeue()));
            var config = new SteamApiConfig { ApiKey = TestKey };

            using (var client = new SteamApiClient(config, other, catalog))
            {
                // Act.
                await client.GetAppListAsync();
                await client.GetAppNewsAsync(new GetNewsRequest(appId));
                await client.GetFeaturedCategoriesAsync();

                // Assert.
                Assert.Equal(1, catalog.CallCount);
                Assert.Equal(2, other.CallCount);
                Assert.Equal(3, requests.Count);
                AssertCatalogRequest(requests[0], CatalogUrl);
                AssertNoKey(requests[1]);
                AssertNoKey(requests[2]);
            }
        }

        [Theory]
        [ClassData(typeof(InvalidCatalogConfigurationCases))]
        public async Task GetAppListAsync_InvalidConfiguration_FailsBeforeSending(String problem)
        {
            // Arrange.
            var key = InvalidCatalogConfigurationCases.GetKey(problem);
            var origin = InvalidCatalogConfigurationCases.GetOrigin(problem);
            var handler = new StubHttpMessageHandler(request => StubHttpMessageHandler.Json(SteamResponses.AppList));
            using (var client = CreateClient(handler, key, origin))
            {
                // Act.
                Func<Task> load = () => client.GetAppListAsync();

                // Assert.
                var error = await Assert.ThrowsAsync<InvalidOperationException>(load);
                Assert.Equal(0, handler.CallCount);
                if (!String.IsNullOrWhiteSpace(key))
                {
                    Assert.DoesNotContain(key, error.ToString());
                }
            }
        }

        [Theory]
        [ClassData(typeof(InvalidCatalogPageCases))]
        public async Task GetAppListAsync_InvalidSecondPage_RejectsTheCatalog(String problem)
        {
            // Arrange.
            var body = InvalidCatalogPageCases.GetBody(problem);
            var handler = CreateTwoPageHandler(StubHttpMessageHandler.Json(body));
            using (var client = CreateClient(handler))
            {
                // Act.
                Func<Task> load = () => client.GetAppListAsync();

                // Assert.
                var error = await Assert.ThrowsAsync<SteamApiBadRequestException>(load);
                Assert.Equal(2, handler.CallCount);
                Assert.DoesNotContain(TestKey, error.ToString());
            }
        }

        [Fact]
        public async Task GetAppListAsync_DeclaredUtf16_DecodesAccentedName()
        {
            // Arrange.
            var body = CreateAppList(CreateApp(42, AccentedName));
            var handler = new StubHttpMessageHandler(request => new HttpResponseMessage
            {
                Content = new StringContent(body, Encoding.Unicode, "application/json"),
            });
            using (var client = CreateClient(handler))
            {
                // Act.
                var catalog = await client.GetAppListAsync();

                // Assert.
                Assert.Equal(AccentedName, Assert.Single(catalog.Apps).Name);
                Assert.Equal(1, handler.CallCount);
            }
        }

        [Theory]
        [ClassData(typeof(CatalogUtf8HeaderCases))]
        public async Task GetAppListAsync_Utf8Body_PreservesAccentedAndDateLikeNames(String contentType)
        {
            // Arrange.
            const String dateLikeName = "2020-01-01T00:00:00Z";
            var body = CreateAppList(CreateApp(1, AccentedName) + "," + CreateApp(2, dateLikeName));
            var handler = new StubHttpMessageHandler(request =>
            {
                var content = new ByteArrayContent(Encoding.UTF8.GetBytes(body));
                content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
                return new HttpResponseMessage { Content = content };
            });
            using (var client = CreateClient(handler))
            {
                // Act.
                var catalog = await client.GetAppListAsync();

                // Assert.
                Assert.Equal(new[] { AccentedName, dateLikeName }, catalog.Apps.Select(app => app.Name));
                Assert.Equal(1, handler.CallCount);
            }
        }

        [Fact]
        public async Task GetAppListAsync_PartialSecondPage_RejectsValidJson()
        {
            // Arrange.
            var partial = StubHttpMessageHandler.Json(SteamResponses.AppList);
            partial.StatusCode = HttpStatusCode.PartialContent;
            var handler = CreateTwoPageHandler(partial);
            using (var client = CreateClient(handler))
            {
                // Act.
                Func<Task> load = () => client.GetAppListAsync();

                // Assert.
                await Assert.ThrowsAsync<HttpRequestException>(load);
                Assert.Equal(2, handler.CallCount);
            }
        }

        [Fact]
        public async Task GetAppListAsync_SecondPageRedirect_FailsWithoutExposingKey()
        {
            // Arrange.
            var redirect = new HttpResponseMessage(HttpStatusCode.Redirect)
            {
                Headers = { Location = new Uri("https://other.invalid/") },
                ReasonPhrase = TestKey,
            };
            var handler = CreateTwoPageHandler(redirect);
            using (var client = CreateClient(handler))
            {
                // Act.
                Func<Task> load = () => client.GetAppListAsync();

                // Assert.
                var error = await Assert.ThrowsAsync<HttpRequestException>(load);
                Assert.Equal(2, handler.CallCount);
                Assert.DoesNotContain(TestKey, error.ToString());
            }
        }

        [Fact]
        public async Task GetAppListAsync_CanceledDuringFirstRequest_StopsBeforeNextPage()
        {
            // Arrange.
            using (var source = new CancellationTokenSource())
            {
                var handler = new StubHttpMessageHandler(request =>
                {
                    source.Cancel();
                    return StubHttpMessageHandler.Json(FirstPage);
                });

                using (var client = CreateClient(handler))
                {
                    // Act.
                    Func<Task> load = () => client.GetAppListAsync(source.Token);

                    // Assert.
                    await Assert.ThrowsAnyAsync<OperationCanceledException>(load);
                    Assert.Equal(1, handler.CallCount);
                }
            }
        }

        #endregion

        #region Dispose Tests

        [Fact]
        public async Task Dispose_CalledTwice_StopsCatalogAndStoreRequests()
        {
            // Arrange.
            var handler = new StubHttpMessageHandler(request => StubHttpMessageHandler.Json(SteamResponses.AppList));
            var catalog = new StubHttpMessageHandler(request => StubHttpMessageHandler.Json(SteamResponses.AppList));
            var client = new SteamApiClient(new SteamApiConfig { ApiKey = TestKey }, handler, catalog);

            // Act.
            client.Dispose();
            client.Dispose();

            // Assert.
            await Assert.ThrowsAsync<ObjectDisposedException>(() => client.GetAppListAsync());
            await Assert.ThrowsAsync<ObjectDisposedException>(() => client.GetFeaturedAppsAsync());
            Assert.Equal(0, handler.CallCount);
            Assert.Equal(0, catalog.CallCount);
            Assert.True(handler.IsDisposed);
            Assert.True(catalog.IsDisposed);
        }

        #endregion

        #region Helper Methods

        private static SteamApiClient CreateClient(
            StubHttpMessageHandler handler,
            String key = TestKey,
            String origin = Origin,
            Int32 retries = 0
        )
        {
            var config = new SteamApiConfig
            {
                ApiKey = key,
                SteamPoweredBaseUrl = origin,
                RetryAttempts = retries,
                RetryBackoffExponent = 0,
            };
            return new SteamApiClient(config, handler);
        }

        private static String CreateApp(Int32 id, String name)
        {
            return $@"{{""appid"":{id},""name"":""{name}""}}";
        }

        private static String CreateAppList(String apps)
        {
            return @"{""response"":{""apps"":[" + apps + "]}}";
        }

        private static String CreatePage(String apps, Int32 lastAppId, Boolean more)
        {
            var flag = more ? "true" : "false";
            return @"{""response"":{""apps"":[" + apps + @"],""have_more_results"":" + flag +
                @",""last_appid"":" + lastAppId + "}}";
        }

        private static StubHttpMessageHandler CreateTwoPageHandler(HttpResponseMessage secondPage)
        {
            var pages = new Queue<HttpResponseMessage>(new[] { StubHttpMessageHandler.Json(FirstPage), secondPage });
            return new StubHttpMessageHandler(request => pages.Dequeue());
        }

        private static StubHttpMessageHandler CreateRecordingHandler(
            List<HttpRequestMessage> requests,
            Func<HttpResponseMessage> respond
        )
        {
            return new StubHttpMessageHandler(request =>
            {
                requests.Add(request);
                return respond();
            });
        }

        private static void AssertCatalogRequest(HttpRequestMessage request, String url)
        {
            StubHttpMessageHandler.AssertUrl(url, request);
            Assert.Equal(TestKey, Assert.Single(request.Headers.GetValues(KeyHeader)));
        }

        private static void AssertNoKey(HttpRequestMessage request)
        {
            Assert.False(request.Headers.Contains(KeyHeader));
            Assert.DoesNotContain(TestKey, request.RequestUri.AbsoluteUri);
        }

        #endregion
    }
}
