using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using SteamWebApiLib;
using SteamWebApiLib.Exceptions;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLibTests.Helpers.Stubs.Http;
using SteamWebApiLibTests.TestCases;
using Xunit;
using static SteamWebApiLibTests.Helpers.Stubs.Http.CatalogPages;

namespace SteamWebApiLibTests
{
    public sealed class StoreCatalogTests
    {
        private const String CatalogUrl = CatalogFixture.CatalogUrl;
        private const String TestKey = CatalogFixture.TestKey;

        private const String KeyHeader = "x-webapi-key";
        private const String AccentedName = "Café";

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
            var middleUrl = CatalogUrl + "&last_appid=" + FirstAppId;
            var lastUrl = CatalogUrl + "&last_appid=" + DlcId;
            using (var fixture = CatalogFixture.WithMiddlePageRetry(
                origin: CatalogFixture.Origin + ":443/",
                retries: 1,
                failure: HttpStatusCode.ServiceUnavailable,
                retryBody: Middle
            ))
            {
                // Act.
                var catalog = await fixture.Client.GetAppListAsync();

                // Assert.
                Assert.NotNull(catalog.Apps);
                Assert.All(catalog.Apps, app => Assert.NotNull(app));
                Assert.Equal(new Int32?[] { FirstAppId, GameId, DlcId, MovieId }, catalog.Apps.Select(app => app?.AppId));
                Assert.Equal(new[] { FirstAppName, Game, Dlc, Movie }, catalog.Apps.Select(app => app?.Name));
                Assert.Equal(0, fixture.RemainingPages);
                Assert.All(fixture.Responses, AssertDisposed);
                var requests = fixture.Requests;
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
            var newsUrl = $"{CatalogFixture.Origin}/ISteamNews/GetNewsForApp/v0002/?format=json&appid={appId}";
            const String storeUrl = "https://store.steampowered.com/api/featuredcategories";
            using (var fixture = CatalogFixture.WithNewsAndStore(appId))
            {
                // Act.
                await fixture.Client.GetAppListAsync();
                await fixture.Client.GetAppNewsAsync(new GetNewsRequest(appId));
                await fixture.Client.GetFeaturedCategoriesAsync();

                // Assert.
                Assert.Equal(1, fixture.CatalogHandler.CallCount);
                Assert.Equal(2, fixture.OtherHandler.CallCount);
                Assert.Equal(3, fixture.Requests.Count);
                AssertCatalogRequest(fixture.Requests[0], CatalogUrl);
                AssertNoKey(fixture.Requests[1], newsUrl);
                AssertNoKey(fixture.Requests[2], storeUrl);
            }
        }

        [Theory]
        [ClassData(typeof(InvalidCatalogConfigurationCases))]
        public async Task GetAppListAsync_InvalidConfiguration_FailsBeforeSending(String problem)
        {
            // Arrange.
            var key = InvalidCatalogConfigurationCases.GetKey(problem);
            var origin = InvalidCatalogConfigurationCases.GetOrigin(problem);
            using (var fixture = CatalogFixture.WithConfiguration(key, origin))
            {
                // Act.
                Func<Task> load = () => fixture.Client.GetAppListAsync();

                // Assert.
                var error = await Assert.ThrowsAsync<InvalidOperationException>(load);
                Assert.Equal(0, fixture.CatalogHandler.CallCount);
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
            using (var fixture = CatalogFixture.WithSecondPage(body))
            {
                // Act.
                Func<Task> load = () => fixture.Client.GetAppListAsync();

                // Assert.
                var error = await Assert.ThrowsAsync<SteamApiBadRequestException>(load);
                Assert.Equal(2, fixture.CatalogHandler.CallCount);
                Assert.DoesNotContain(TestKey, error.ToString());
            }
        }

        [Fact]
        public async Task GetAppListAsync_DeclaredUtf16_DecodesAccentedName()
        {
            // Arrange.
            using (var fixture = CatalogFixture.WithUtf16Name(AccentedName))
            {
                // Act.
                var catalog = await fixture.Client.GetAppListAsync();

                // Assert.
                Assert.NotNull(catalog.Apps);
                Assert.Equal(AccentedName, Assert.Single(catalog.Apps)?.Name);
                Assert.Equal(1, fixture.CatalogHandler.CallCount);
            }
        }

        [Theory]
        [ClassData(typeof(CatalogUtf8HeaderCases))]
        public async Task GetAppListAsync_Utf8Body_PreservesAccentedAndDateLikeNames(String contentType)
        {
            // Arrange.
            const String dateLikeName = "2020-01-01T00:00:00Z";
            using (var fixture = CatalogFixture.WithUtf8Names(contentType, AccentedName, dateLikeName))
            {
                // Act.
                var catalog = await fixture.Client.GetAppListAsync();

                // Assert.
                Assert.NotNull(catalog.Apps);
                Assert.Equal(new[] { AccentedName, dateLikeName }, catalog.Apps.Select(app => app?.Name));
                Assert.Equal(1, fixture.CatalogHandler.CallCount);
            }
        }

        [Fact]
        public async Task GetAppListAsync_LargestAppIdAndZeroCursorOnLastPage_CompletesCatalog()
        {
            // Arrange.
            const String page = @"{""response"":{""apps"":[{""appid"":2147483647,""name"":""Last""}],""last_appid"":0}}";
            using (var fixture = CatalogFixture.WithSecondPage(page))
            {
                // Act.
                var catalog = await fixture.Client.GetAppListAsync();

                // Assert.
                Assert.NotNull(catalog.Apps);
                Assert.Equal(new Int32?[] { FirstAppId, Int32.MaxValue }, catalog.Apps.Select(app => app?.AppId));
                Assert.Equal(2, fixture.CatalogHandler.CallCount);
            }
        }

        [Fact]
        public async Task GetAppListAsync_PartialSecondPage_RejectsValidJson()
        {
            // Arrange.
            using (var fixture = CatalogFixture.WithSecondPage(SteamResponses.AppList, HttpStatusCode.PartialContent))
            {
                // Act.
                Func<Task> load = () => fixture.Client.GetAppListAsync();

                // Assert.
                await Assert.ThrowsAsync<HttpRequestException>(load);
                Assert.Equal(2, fixture.CatalogHandler.CallCount);
            }
        }

        [Fact]
        public async Task GetAppListAsync_SecondPageRedirect_FailsWithoutExposingKey()
        {
            // Arrange.
            using (var fixture = CatalogFixture.WithSecondPageRedirect("https://other.invalid/", reasonPhrase: TestKey))
            {
                // Act.
                Func<Task> load = () => fixture.Client.GetAppListAsync();

                // Assert.
                var error = await Assert.ThrowsAsync<HttpRequestException>(load);
                Assert.Equal(2, fixture.CatalogHandler.CallCount);
                Assert.DoesNotContain(TestKey, error.ToString());
            }
        }

        [Fact]
        public async Task GetAppListAsync_CanceledDuringFirstRequest_StopsBeforeNextPage()
        {
            // Arrange.
            using (var fixture = CatalogFixture.CancelDuringFirstRequest())
            {
                // Act.
                Func<Task> load = () => fixture.Client.GetAppListAsync(fixture.Token);

                // Assert.
                await Assert.ThrowsAnyAsync<OperationCanceledException>(load);
                Assert.True(fixture.Token.IsCancellationRequested);
                Assert.Equal(1, fixture.CatalogHandler.CallCount);
            }
        }

        #endregion

        #region Dispose Tests

        [Fact]
        public async Task Dispose_CalledTwice_StopsCatalogAndStoreRequests()
        {
            // Arrange.
            using (var fixture = CatalogFixture.WithSeparateHandlers())
            {
                // Act.
                fixture.Client.Dispose();
                fixture.Client.Dispose();

                // Assert.
                await Assert.ThrowsAsync<ObjectDisposedException>(() => fixture.Client.GetAppListAsync());
                await Assert.ThrowsAsync<ObjectDisposedException>(() => fixture.Client.GetFeaturedAppsAsync());
                Assert.NotSame(fixture.OtherHandler, fixture.CatalogHandler);
                Assert.Equal(0, fixture.OtherHandler.CallCount);
                Assert.Equal(0, fixture.CatalogHandler.CallCount);
                Assert.True(fixture.OtherHandler.IsDisposed);
                Assert.True(fixture.CatalogHandler.IsDisposed);
            }
        }

        #endregion

        #region Helper Methods

        private static void AssertDisposed(HttpResponseMessage response)
        {
            var status = response.StatusCode;
            Assert.Throws<ObjectDisposedException>(() =>
            {
                response.StatusCode = status;
            });
        }

        private static void AssertCatalogRequest(HttpRequestMessage request, String url)
        {
            StubHttpMessageHandler.AssertUrl(url, request);
            Assert.Equal(TestKey, Assert.Single(request.Headers.GetValues(KeyHeader)));
        }

        private static void AssertNoKey(HttpRequestMessage request, String url)
        {
            StubHttpMessageHandler.AssertUrl(url, request);
            Assert.False(request.Headers.Contains(KeyHeader));
            Assert.NotNull(request.RequestUri);
            Assert.DoesNotContain(TestKey, request.RequestUri.AbsoluteUri);
        }

        #endregion
    }
}
