using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using SteamWebApiLib.Exceptions;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;
using SteamWebApiLib.Tests.TestCases;
using Xunit;

namespace SteamWebApiLib.Tests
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
        public async Task GetSteamAppAsync_InvalidDetails_ThrowsBadRequest(TestCase<InvalidResponse> testCase)
        {
            // Arrange.
            var body = testCase.Value.Body;

            using (var fixture = ResponseFixture.ForJson(AppUrl, body, RequestedId))
            {
                // Act & Assert.
                await Assert.ThrowsAsync<SteamApiBadRequestException>(
                    () => fixture.Client.GetSteamAppAsync(RequestedId)
                );
                Assert.Equal(1, fixture.CallCount);
            }
        }

        [Fact]
        public async Task GetSteamAppAsync_RequiredAgeWithoutWholeNumber_RejectsResponse()
        {
            // Arrange.
            foreach (var age in new[] { @"""Mature""", @"""17.5""", @"""2024-01-01T10:00:00Z""", "1.5", "true", @"""-1+""" })
            {
                var body = @"{""$id"":{""success"":true,""data"":{""steam_appid"":$id,""required_age"":" + age + "}}}";
                using (var fixture = ResponseFixture.ForJson(AppUrl, body, RequestedId))
                {
                    // Act & Assert.
                    await Assert.ThrowsAnyAsync<JsonException>(() => fixture.Client.GetSteamAppAsync(RequestedId));
                }
            }
        }

        [Theory]
        [ClassData(typeof(RequiredAgeCases))]
        public async Task GetSteamAppAsync_UnusualRequiredAge_KeepsAppDetails(TestCase<RequiredAge> testCase)
        {
            // Arrange.
            var age = testCase.Value;
            var body = @"{""$id"":{""success"":true,""data"":{""required_age"":" + age.Json + @",""steam_appid"":$id}}}";
            using (var fixture = ResponseFixture.ForJson(AppUrl, body, RequestedId))
            {
                // Act.
                var app = await fixture.Client.GetSteamAppAsync(RequestedId);

                // Assert.
                Assert.Equal(age.Expected, app.RequiredAge);
                Assert.Contains($@"""required_age"":{age.Expected},", JsonConvert.SerializeObject(app));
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
        public async Task GetPackageInfoAsync_InvalidDetails_ThrowsBadRequest(TestCase<InvalidResponse> testCase)
        {
            // Arrange.
            var body = testCase.Value.Body;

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
        public async Task GetAppNewsAsync_MissingOrMismatchedNews_ThrowsBadRequest(TestCase<InvalidResponse> testCase)
        {
            // Arrange.
            var body = testCase.Value.Body;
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
        public async Task GetReviewsAsync_ResponseWithoutPage_ThrowsBadRequest(TestCase<InvalidResponse> testCase)
        {
            // Arrange.
            var body = testCase.Value.Body;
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

        [Fact]
        public async Task GetReviewsAsync_ListWithoutCount_KeepsReviews()
        {
            // Arrange.
            using (var fixture = new ReviewsFixture(@"{""response"":{""query_summary"":{},""reviews"":[{""review"":""Fun""}]}}"))
            {
                // Act.
                var page = await fixture.Client.GetReviewsAsync(new GetReviewsRequest(RequestedId));

                // Assert.
                Assert.NotNull(page.Reviews);
                Assert.Equal("Fun", Assert.Single(page.Reviews).Comment);
                Assert.Equal(0, page.QuerySummary?.NumReviews);
            }
        }

        [Theory]
        [ClassData(typeof(ReviewCounterCases))]
        public async Task GetReviewsAsync_CounterOutsideInt32_KeepsReviewPage(TestCase<ReviewCounter> testCase)
        {
            // Arrange.
            var counter = testCase.Value;
            var body = @"{""response"":{""reviews"":[{""votes_up"":$n,""votes_funny"":$n,""comment_count"":$n,""review"":""Fun""}]}}";
            using (var fixture = new ReviewsFixture(body.Replace("$n", counter.Json)))
            {
                // Act.
                var page = await fixture.Client.GetReviewsAsync(new GetReviewsRequest(RequestedId));

                // Assert.
                Assert.NotNull(page.Reviews);
                var review = Assert.Single(page.Reviews);
                Assert.Equal(counter.Expected, review.VotesUp);
                Assert.Equal(counter.Expected, review.VotesFunny);
                Assert.Equal(counter.Expected, review.CommentCount);
                Assert.Equal("Fun", review.Comment);
            }
        }

        [Fact]
        public async Task GetReviewsAsync_CounterWithoutNumber_RejectsResponse()
        {
            // Arrange.
            foreach (var value in new[] { @"{""voted_up"":true}", @"""12bad""", "true", "1.5", "null" })
            {
                using (var fixture = new ReviewsFixture(@"{""response"":{""reviews"":[{""votes_up"":" + value + "}]}}"))
                {
                    // Act & Assert.
                    await Assert.ThrowsAnyAsync<JsonException>(
                        () => fixture.Client.GetReviewsAsync(new GetReviewsRequest(RequestedId))
                    );
                }
            }
        }

        #endregion

        #region Featured Requests

        [Theory]
        [ClassData(typeof(FeaturedSectionCases))]
        public async Task FeaturedRequests_OnlyOneSection_AcceptResponse(TestCase<FeaturedSection> testCase)
        {
            // Arrange.
            var section = testCase.Value;
            var body = @"{""status"":1," + section.Json + "}";
            using (var fixture = ResponseFixture.ForJson($"{Store}/api/{section.Method}", body))
            {
                // Act.
                Task request = section.Method == "featured"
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
