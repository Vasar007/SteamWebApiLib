using System;
using System.Threading.Tasks;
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
        private const String MissingData = @"{""status"":1}";
        private const String Store = "https://store.steampowered.com";
        private static readonly String AppUrl = $"{Store}/api/appdetails?appids={RequestedId}";
        private static readonly String PackageUrl = $"{Store}/api/packagedetails?packageids={RequestedId}";
        private static readonly String NewsUrl =
            $"https://api.steampowered.com/ISteamNews/GetNewsForApp/v0002/?format=json&appid={RequestedId}";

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
            using (var fixture = ResponseFixture.ForJson(AppUrl, body, RequestedId, RequestedName))
            {
                // Act.
                var app = await fixture.Client.GetSteamAppAsync(RequestedId);

                // Assert.
                Assert.Equal(1, fixture.CallCount);
                Assert.Equal(RequestedId, app.SteamAppId);
                Assert.Equal(RequestedName, app.Name);
            }
        }

        [Fact]
        public async Task GetSteamAppAsync_WrongIdInMatchingEntry_ThrowsBadRequest()
        {
            // Arrange.
            const String body = @"{""$id"":{""success"":true,""data"":{""steam_appid"":7,""name"":""Other""}}}";

            using (var fixture = ResponseFixture.ForJson(AppUrl, body, RequestedId))
            {
                // Act & Assert.
                await Assert.ThrowsAsync<SteamApiBadRequestException>(
                    () => fixture.Client.GetSteamAppAsync(RequestedId)
                );
                Assert.Equal(1, fixture.CallCount);
            }
        }

        [Theory]
        [ClassData(typeof(InvalidDetailsCases))]
        public async Task GetSteamAppAsync_InvalidDetails_ThrowsBadRequest(String problem)
        {
            // Arrange.
            var body = InvalidDetailsCases.GetBody(problem);

            using (var fixture = ResponseFixture.ForJson(AppUrl, body, RequestedId))
            {
                // Act & Assert.
                await Assert.ThrowsAsync<SteamApiBadRequestException>(
                    () => fixture.Client.GetSteamAppAsync(RequestedId)
                );
                Assert.Equal(1, fixture.CallCount);
            }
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
            using (var fixture = ResponseFixture.ForJson(PackageUrl, body, RequestedId, RequestedName))
            {
                // Act.
                var package = await fixture.Client.GetPackageInfoAsync(RequestedId);

                // Assert.
                Assert.Equal(1, fixture.CallCount);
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

            using (var fixture = ResponseFixture.ForJson(PackageUrl, body, RequestedId))
            {
                // Act & Assert.
                await Assert.ThrowsAsync<SteamApiBadRequestException>(
                    () => fixture.Client.GetPackageInfoAsync(RequestedId)
                );
                Assert.Equal(1, fixture.CallCount);
            }
        }

        #endregion

        #region GetAppNewsAsync Tests

        [Fact]
        public async Task GetAppNewsAsync_RequestChangesInFlight_ValidatesOriginalAppId()
        {
            // Arrange.
            const Int32 changedAppId = 7;
            var request = new GetNewsRequest(RequestedId);
            using (var fixture = ResponseFixture.ForNewsWithAppIdChange(NewsUrl, request, changedAppId))
            {
                // Act.
                var news = await fixture.Client.GetAppNewsAsync(request);

                // Assert.
                Assert.Equal(changedAppId, request.AppId);
                Assert.Equal(RequestedId, news.AppId);
                Assert.Equal(1, fixture.CallCount);
            }
        }

        [Fact]
        public async Task GetAppNewsAsync_EmptyNewsAfterMetadata_ReturnsEmptyList()
        {
            // Arrange.
            const String body = @"{""meta"":{},""appnews"":{""appid"":$id,""newsitems"":[]}}";
            var request = new GetNewsRequest(RequestedId);
            using (var fixture = ResponseFixture.ForJson(NewsUrl, body, RequestedId))
            {
                // Act.
                var news = await fixture.Client.GetAppNewsAsync(request);

                // Assert.
                Assert.Equal(RequestedId, news.AppId);
                Assert.Equal(1, fixture.CallCount);
                Assert.NotNull(news.NewsItems);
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

            using (var fixture = ResponseFixture.ForJson(NewsUrl, body, RequestedId))
            {
                // Act & Assert.
                await Assert.ThrowsAsync<SteamApiBadRequestException>(
                    () => fixture.Client.GetAppNewsAsync(request)
                );
                Assert.Equal(1, fixture.CallCount);
            }
        }

        #endregion

        #region GetReviewsAsync Tests

        [Fact]
        public async Task GetReviewsAsync_EmptyListWithZeroCount_ReturnsEmptyPage()
        {
            // Arrange.
            const String body = @"{""response"":{""query_summary"":{""num_reviews"":0},""reviews"":[],""cursor"":""next""}}";
            using (var fixture = new ReviewsFixture(body))
            {
                // Act.
                var page = await fixture.Client.GetReviewsAsync(new GetReviewsRequest(RequestedId));

                // Assert.
                Assert.NotNull(page.Reviews);
                Assert.Empty(page.Reviews);
                Assert.Equal("next", page.Cursor);
            }
        }

        [Theory]
        [ClassData(typeof(InvalidReviewsCases))]
        public async Task GetReviewsAsync_ResponseWithoutPage_ThrowsBadRequest(String problem)
        {
            // Arrange.
            var body = InvalidReviewsCases.GetBody(problem);
            var request = new GetReviewsRequest(RequestedId);

            using (var fixture = new ReviewsFixture(body))
            {
                // Act & Assert.
                await Assert.ThrowsAsync<SteamApiBadRequestException>(
                    () => fixture.Client.GetReviewsAsync(request)
                );
                Assert.Single(fixture.Inputs);
            }
        }

        #endregion

        #region Featured Requests

        [Theory]
        [ClassData(typeof(FeaturedSectionCases))]
        public async Task FeaturedRequests_OnlyOneSection_AcceptResponse(String method, String section)
        {
            // Arrange.
            var body = @"{""status"":1," + section + "}";
            using (var fixture = ResponseFixture.ForJson($"{Store}/api/{method}", body))
            {
                // Act.
                Task request = method == "featured"
                    ? fixture.Client.GetFeaturedAppsAsync()
                    : fixture.Client.GetFeaturedCategoriesAsync();
                await request;

                // Assert.
                Assert.Equal(1, fixture.CallCount);
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_UpperCaseSection_AcceptsResponse()
        {
            // Arrange.
            using (var fixture = ResponseFixture.ForJson(Store + "/api/featured", @"{""FEATURED_WIN"":[{""id"":42}],""status"":1}"))
            {
                // Act.
                var apps = await fixture.Client.GetFeaturedAppsAsync();

                // Assert.
                Assert.NotNull(apps.FeaturedWin);
                Assert.Equal(42, Assert.Single(apps.FeaturedWin)?.Id);
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_MissingStatusOrData_ThrowsBadRequest()
        {
            // Arrange.
            const String url = Store + "/api/featured";
            foreach (var body in new[] { MissingData, @"{""featured_win"":[]}", @"{""status"":2,""featured_win"":{}}" })
            {
                using (var fixture = ResponseFixture.ForJson(url, body))
                {
                    // Act & Assert.
                    await Assert.ThrowsAsync<SteamApiBadRequestException>(
                        () => fixture.Client.GetFeaturedAppsAsync()
                    );
                    Assert.Equal(1, fixture.CallCount);
                }
            }
        }

        [Fact]
        public async Task GetFeaturedCategoriesAsync_MissingStatusOrData_ThrowsBadRequest()
        {
            // Arrange.
            const String url = Store + "/api/featuredcategories";
            foreach (var body in new[] { MissingData, @"{""top_sellers"":{}}", @"{""status"":2,""top_sellers"":[]}" })
            {
                using (var fixture = ResponseFixture.ForJson(url, body))
                {
                    // Act & Assert.
                    await Assert.ThrowsAsync<SteamApiBadRequestException>(
                        () => fixture.Client.GetFeaturedCategoriesAsync()
                    );
                    Assert.Equal(1, fixture.CallCount);
                }
            }
        }

        #endregion
    }
}
