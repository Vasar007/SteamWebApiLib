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
using Xunit;

namespace SteamWebApiLibTests
{
    public sealed class StoreCatalogTests
    {
        private const String Origin = "https://api.steampowered.com";
        internal const String CatalogUrl = Origin + "/IStoreService/GetAppList/v1/" +
            "?include_games=true&include_dlc=true&include_software=true&include_videos=true&include_hardware=true";
        internal const String TestKey = "0123456789abcdef0123456789ABCDEF";
        private const String FirstPage = @"{""response"":{
            ""apps"":[{""appid"":5,""name"":""Hardware""}],""have_more_results"":true,""last_appid"":5
        }}";

        public StoreCatalogTests()
        {
        }

        #region GetAppListAsync Tests

        [Fact]
        public async Task GetAppListAsync_RetriesOnlyTheFailedPageAndStopsAtTheLastPage()
        {
            // Arrange.
            const String lastPage = @"{""response"":{
                ""apps"":[{""appid"":30,""name"":""Movie""}],""have_more_results"":false,""last_appid"":30
            }}";
            var pages = new Queue<HttpResponseMessage>(new[]
            {
                StubHttpMessageHandler.Json(FirstPage),
                new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
                StubHttpMessageHandler.Json(@"{""response"":{
                    ""apps"":[{""appid"":10,""name"":""Game""},{""appid"":20,""name"":""DLC""}],
                    ""have_more_results"":true,""last_appid"":20
                }}"),
                StubHttpMessageHandler.Json(lastPage),
            });
            var requests = new List<HttpRequestMessage>();
            var handler = new StubHttpMessageHandler(request =>
            {
                requests.Add(request);
                return pages.Dequeue();
            });

            using (var client = CreateClient(handler, origin: Origin + ":443/", retries: 1))
            {
                // Act.
                var result = await client.GetAppListAsync();

                // Assert.
                Assert.Equal(new[] { 5, 10, 20, 30 }, result.Apps.Select(app => app.AppId));
                Assert.Equal(new[] { "Hardware", "Game", "DLC", "Movie" }, result.Apps.Select(app => app.Name));
                Assert.Equal(4, requests.Distinct().Count());
                Assert.Empty(pages);
                AssertCatalogRequest(requests[0], CatalogUrl);
                AssertCatalogRequest(requests[1], CatalogUrl + "&last_appid=5");
                AssertCatalogRequest(requests[2], CatalogUrl + "&last_appid=5");
                AssertCatalogRequest(requests[3], CatalogUrl + "&last_appid=20");
            }
        }

        [Fact]
        public async Task GetAppListAsync_KeepsTheKeyOffNewsAndStoreRequests()
        {
            // Arrange.
            const Int32 appId = 440;
            var bodies = new Queue<String>(new[]
            {
                SteamResponses.WithId(SteamResponses.News, appId),
                SteamResponses.FeaturedCategories,
            });
            var requests = new List<HttpRequestMessage>();
            var catalog = new StubHttpMessageHandler(request =>
            {
                requests.Add(request);
                return StubHttpMessageHandler.Json(SteamResponses.AppList);
            });
            var handler = new StubHttpMessageHandler(request =>
            {
                requests.Add(request);
                return StubHttpMessageHandler.Json(bodies.Dequeue());
            });
            var config = new SteamApiConfig { ApiKey = TestKey };

            using (var client = new SteamApiClient(config, handler, catalog))
            {
                // Act.
                await client.GetAppListAsync();
                await client.GetAppNewsAsync(new GetNewsRequest(appId));
                await client.GetFeaturedCategoriesAsync();

                // Assert.
                Assert.Equal(1, catalog.CallCount);
                Assert.Equal(2, handler.CallCount);
                Assert.Equal(3, requests.Count);
                Assert.All(requests.Skip(1), request =>
                {
                    Assert.False(request.Headers.Contains("x-webapi-key"));
                    Assert.DoesNotContain(TestKey, request.RequestUri.AbsoluteUri);
                });
                AssertCatalogRequest(requests[0], CatalogUrl);
            }
        }

        [Theory]
        [ClassData(typeof(InvalidConfigurations))]
        public async Task GetAppListAsync_RejectsInvalidConfigurationBeforeSending(String key, String origin)
        {
            // Arrange.
            var handler = new StubHttpMessageHandler(request => StubHttpMessageHandler.Json(SteamResponses.AppList));
            using (var client = CreateClient(handler, key, origin))
            {
                // Act.
                var error = await Assert.ThrowsAsync<InvalidOperationException>(() => client.GetAppListAsync());

                // Assert.
                Assert.Equal(0, handler.CallCount);
                if (!String.IsNullOrWhiteSpace(key))
                {
                    Assert.DoesNotContain(key, error.ToString());
                }
            }
        }

        [Theory]
        [ClassData(typeof(InvalidPages))]
        public async Task GetAppListAsync_RejectsInvalidSecondPage(String body)
        {
            // Arrange.
            var pages = new Queue<String>(new[] { FirstPage, body });
            var handler = new StubHttpMessageHandler(request => StubHttpMessageHandler.Json(pages.Dequeue()));
            using (var client = CreateClient(handler))
            {
                // Act.
                var error = await Assert.ThrowsAsync<SteamApiBadRequestException>(() => client.GetAppListAsync());

                // Assert.
                Assert.Equal(2, handler.CallCount);
                Assert.DoesNotContain(TestKey, error.ToString());
            }
        }

        [Fact]
        public async Task GetAppListAsync_UsesTheDeclaredEncodingForNames()
        {
            const String name = "Café";
            const String body = @"{""response"":{""apps"":[{""appid"":42,""name"":""" + name + @"""}]}}";
            var handler = new StubHttpMessageHandler(request => new HttpResponseMessage
            {
                Content = new StringContent(body, Encoding.Unicode, "application/json"),
            });
            using (var client = CreateClient(handler))
            {
                var catalog = await client.GetAppListAsync();

                Assert.Equal(name, Assert.Single(catalog.Apps).Name);
                Assert.Equal(1, handler.CallCount);
            }
        }

        [Theory]
        [ClassData(typeof(Utf8Headers))]
        public async Task GetAppListAsync_PreservesUtf8AndDateLikeNames(String contentType)
        {
            const String first = "Café";
            const String second = "2020-01-01T00:00:00Z";
            const String body = @"{""response"":{""apps"":[
                {""appid"":1,""name"":""" + first + @"""},
                {""appid"":2,""name"":""" + second + @"""}
            ]}}";
            var handler = new StubHttpMessageHandler(request =>
            {
                var content = new ByteArrayContent(Encoding.UTF8.GetBytes(body));
                content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
                return new HttpResponseMessage { Content = content };
            });
            using (var client = CreateClient(handler))
            {
                var catalog = await client.GetAppListAsync();

                Assert.Equal(new[] { first, second }, catalog.Apps.Select(app => app.Name));
                Assert.Equal(1, handler.CallCount);
            }
        }

        [Fact]
        public async Task GetAppListAsync_RejectsPartialContentEvenWithValidJson()
        {
            // Arrange.
            var partial = StubHttpMessageHandler.Json(SteamResponses.AppList);
            partial.StatusCode = HttpStatusCode.PartialContent;
            var pages = new Queue<HttpResponseMessage>(new[] { StubHttpMessageHandler.Json(FirstPage), partial });
            var handler = new StubHttpMessageHandler(request => pages.Dequeue());
            using (var client = CreateClient(handler))
            {
                // Act & Assert.
                await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAppListAsync());
                Assert.Equal(2, handler.CallCount);
            }
        }

        [Fact]
        public void CatalogTransportDoesNotForwardTheKeyOnRedirect()
        {
            using (var client = new SteamApiClient())
            {
                var handler = Assert.IsType<HttpClientHandler>(client.CatalogHandler);
                Assert.False(handler.AllowAutoRedirect);
            }
        }

        [Fact]
        public async Task GetAppListAsync_RejectsARedirectOnTheSecondPage()
        {
            // Arrange.
            var redirect = new HttpResponseMessage(HttpStatusCode.Redirect)
            {
                Headers = { Location = new Uri("https://other.invalid/") },
                ReasonPhrase = TestKey,
            };
            var pages = new Queue<HttpResponseMessage>(new[] { StubHttpMessageHandler.Json(FirstPage), redirect });
            var handler = new StubHttpMessageHandler(request => pages.Dequeue());
            using (var client = CreateClient(handler))
            {
                // Act.
                var error = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAppListAsync());

                // Assert.
                Assert.Equal(2, handler.CallCount);
                Assert.DoesNotContain(TestKey, error.ToString());
            }
        }

        [Fact]
        public async Task GetAppListAsync_CancellationStopsBeforeTheNextPage()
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
                    // Act & Assert.
                    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetAppListAsync(source.Token));
                    Assert.Equal(1, handler.CallCount);
                }
            }
        }

        #endregion

        #region Dispose Tests

        [Fact]
        public async Task Dispose_StopsBothCatalogAndStoreRequests()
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

        private static void AssertCatalogRequest(HttpRequestMessage request, String url)
        {
            StubHttpMessageHandler.AssertUrl(url, request);
            Assert.Equal(TestKey, Assert.Single(request.Headers.GetValues("x-webapi-key")));
        }

        #endregion

        public sealed class Utf8Headers : List<Object[]>
        {
            public Utf8Headers()
            {
                Add(new Object[] { "application/json" });
                Add(new Object[] { "application/json; charset=\"utf-8\"" });
            }
        }

        public sealed class InvalidConfigurations : List<Object[]>
        {
            public InvalidConfigurations()
            {
                Add(new Object[] { null, Origin });
                Add(new Object[] { "", Origin });
                Add(new Object[] { " ", Origin });
                Add(new Object[] { "short", Origin });
                Add(new Object[] { new String('z', 32), Origin });
                Add(new Object[] { new String('a', 33), Origin });
                Add(new Object[] { new String('a', 30) + "\r\n", Origin });
                Add(new Object[] { TestKey, "http://api.steampowered.com" });
                Add(new Object[] { TestKey, Origin + ".invalid" });
                Add(new Object[] { TestKey, Origin + ":444" });
                Add(new Object[] { TestKey, "https://user@api.steampowered.com" });
            }
        }

        public sealed class InvalidPages : List<Object[]>
        {
            public InvalidPages()
            {
                const String apps = @"""apps"":[{""appid"":10,""name"":""Game""}]";
                Add(new Object[] { @"{""error"":""Unavailable""}" });
                Add(new Object[] { @"{""error"":""Unavailable"",""response"":{" + apps + "}}" });
                Add(new Object[] { @"{""response"":{""error"":""Unavailable""," + apps + "}}" });
                Add(new Object[] { @"{""response"":{""last_appid"":-1," + apps + "}}" });
                Add(new Object[] { @"{""response"":{""apps"":[{""appid"":""10"",""name"":""Game""}]}}" });
                // An unchecked Int32 cast turns this ID into the valid next ID 10.
                Add(new Object[] { @"{""response"":{""apps"":[{""appid"":4294967306,""name"":""Game""}]}}" });
                Add(new Object[] { @"{""response"":{}}" });
                Add(new Object[] { @"{""response"":{""apps"":[]," + apps + @"}}" });
                Add(new Object[] { @"{""response"":{" + apps + @"}} {}" });
                Add(new Object[] { @"{""response"":{""apps"":[{""appid"":5,""name"":""Repeated""}]}}" });
                Add(new Object[] { @"{""response"":{""apps"":[null]}}" });
                Add(new Object[] { @"{""response"":{""apps"":[{""appid"":10}]}}" });
                Add(new Object[] { @"{""response"":{""apps"":[{""name"":""Game""}]}}" });
                Add(new Object[] { @"{""response"":{""apps"":[],""have_more_results"":true,""last_appid"":5}}" });
                Add(new Object[] { @"{""response"":{""apps"":[{""appid"":10,""name"":7}]}}" });
                Add(new Object[] { @"{""response"":{""apps"":[{""appid"":10,""name"":new Date(5)}]}}" });
                Add(new Object[] { @"{""response"":{""have_more_results"":true," + apps + "}}" });
                Add(new Object[] { @"{""response"":{""last_appid"":5,""have_more_results"":true," + apps + "}}" });
                Add(new Object[] { @"{""response"":{""last_appid"":4,""have_more_results"":true," + apps + "}}" });
                Add(new Object[] { @"{""response"":{""last_appid"":11,""have_more_results"":true," + apps + "}}" });
                Add(new Object[] { @"{""response"":{""have_more_results"":""false""," + apps + "}}" });
                Add(new Object[] { @"{""response"":{""" + TestKey + @""":" });
            }
        }
    }
}
