using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SteamWebApiLib;
using SteamWebApiLib.Models.AppDetails;
using SteamWebApiLib.Models.BriefInfo;
using SteamWebApiLib.Models.Common;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Models.Reviews;
using SteamWebApiLibTests.Helpers.Stubs.Http;
using SteamWebApiLibTests.TestCases;
using Xunit;

namespace SteamWebApiLibTests
{
    public sealed class SteamApiClientTests
    {
        private const String ApiUrl = "https://api.invalid";
        private const String StoreUrl = "https://store.invalid";

        public SteamApiClientTests()
        {
        }

        #region Constructor Tests

        [Fact]
        public void Constructor_WithDefaultOrExplicitConfiguration_AllowsDisposalBeforeFirstRequest()
        {
            // Arrange, Act & Assert.
            new SteamApiClient().Dispose();
            new SteamApiClient(new SteamApiConfig()).Dispose();
        }

        #endregion

        #region GetAppListAsync Tests

        [Fact]
        public async Task GetAppListAsync_SinglePage_MapsEachAppIdToItsName()
        {
            // Arrange.
            var handler = CreateHandler(StoreCatalogTests.CatalogUrl, SteamResponses.AppList);
            var config = new SteamApiConfig { ApiKey = StoreCatalogTests.TestKey };

            // Act.
            SteamAppBriefInfoList appList;
            using (var client = new SteamApiClient(config, handler))
            {
                appList = await client.GetAppListAsync();
            }

            // Assert.
            Assert.Equal(1, handler.CallCount);
            Assert.NotNull(appList);
            Assert.NotNull(appList.Apps);

            Assert.Collection(
                appList.Apps,
                app => AssertCatalogApp(app, SteamResponses.FirstAppId, SteamResponses.FirstAppName),
                app => AssertCatalogApp(app, SteamResponses.SecondAppId, SteamResponses.SecondAppName)
            );
        }

        #endregion

        #region GetAppNewsAsync Tests

        [Theory]
        [ClassData(typeof(SteamAppIdCases))]
        public async Task GetAppNewsAsync_DefaultRequest_ReturnsNewsForTheRequestedApp(Int32 appId)
        {
            // Arrange.
            var url = $"{ApiUrl}/ISteamNews/GetNewsForApp/v0002/?format=json&appid={appId}";
            var handler = CreateHandler(url, SteamResponses.News, appId);
            var request = new GetNewsRequest(appId);

            // Act.
            var appNews = await CallOnceAsync(handler, client => client.GetAppNewsAsync(request));

            // Assert.
            Assert.NotNull(appNews);
            Assert.Equal(appId, appNews.AppId);
            Assert.NotNull(appNews.NewsItems);

            Assert.NotEmpty(appNews.NewsItems);
            Assert.All(
                appNews.NewsItems,
                newsItem =>
                {
                    Assert.NotNull(newsItem);
                    Assert.Equal(SteamResponses.NewsId, newsItem.Gid);
                    Assert.True(newsItem.AppId > 0);
                    Assert.Equal(appId, newsItem.AppId);
                    AssertUtc(new DateTimeOffset(2020, 9, 13, 12, 26, 40, TimeSpan.Zero), newsItem.Date);
                    Assert.NotNull(newsItem.Author);
                    Assert.NotNull(newsItem.Contents);
                    Assert.NotNull(newsItem.FeedLabel);
                    Assert.NotNull(newsItem.FeedName);
                    Assert.NotNull(newsItem.Title);
                    Assert.Equal(SteamResponses.NewsTitle, newsItem.Title);
                    Assert.NotNull(newsItem.Url);
                }
            );
        }

        #endregion

        #region GetFeaturedAppsAsync Tests

        [Theory]
        [ClassData(typeof(StoreLocaleCases))]
        public async Task GetFeaturedAppsAsync_WithLocale_ReturnsAppsForEachPlatform(
            CountryCode countryCode,
            Language language,
            String expectedQuery
        )
        {
            // Arrange.
            var url = $"{StoreUrl}/api/featured?{expectedQuery}";
            var handler = CreateHandler(url, SteamResponses.FeaturedApps);

            // Act.
            var featuredApps = await CallOnceAsync(
                handler,
                client => client.GetFeaturedAppsAsync(countryCode, language)
            );

            // Assert.
            Assert.NotNull(featuredApps);
            Assert.NotNull(featuredApps.LargeCapsules);
            Assert.NotNull(featuredApps.Layout);
            AssertPlatformApps(featuredApps.FeaturedLinux, SteamResponses.FirstLinuxAppId);
            AssertPlatformApps(featuredApps.FeaturedMac, SteamResponses.FirstMacAppId);
            AssertPlatformApps(featuredApps.FeaturedWin, SteamResponses.FirstWindowsAppId);
        }

        #endregion

        #region GetFeaturedCategoriesAsync Tests

        [Fact]
        public async Task GetFeaturedCategoriesAsync_DefaultLocale_MapsItemsAndCategoryNames()
        {
            // Arrange.
            const String url = StoreUrl + "/api/featuredcategories";
            var handler = CreateHandler(url, SteamResponses.FeaturedCategories);

            // Act.
            var featuredCategories = await CallOnceAsync(handler, client => client.GetFeaturedCategoriesAsync());

            // Assert.
            Assert.NotNull(featuredCategories);
            Assert.NotNull(featuredCategories.ComingSoon);
            Assert.NotNull(featuredCategories.Genres);
            Assert.NotNull(featuredCategories.NewReleases);
            Assert.NotNull(featuredCategories.Specials);
            Assert.NotNull(featuredCategories.TopSellers);
            Assert.NotNull(featuredCategories.TrailerSlideshow);

            AssertFeaturedApps(featuredCategories.ComingSoon.Items, SteamResponses.ComingSoonAppId);
            AssertFeaturedApps(featuredCategories.NewReleases.Items, SteamResponses.NewReleaseAppId);
            AssertFeaturedApps(featuredCategories.Specials.Items, SteamResponses.SpecialAppId);
            AssertFeaturedApps(featuredCategories.TopSellers.Items, SteamResponses.TopSellerAppId);
            Assert.Equal(SteamResponses.GenresName, featuredCategories.Genres.Name);
            Assert.Equal(SteamResponses.TrailersName, featuredCategories.TrailerSlideshow.Name);
        }

        #endregion

        #region GetPackageInfoAsync Tests

        [Theory]
        [ClassData(typeof(SteamPackageCases))]
        public async Task GetPackageInfoAsync_WithLocale_ReturnsTheRequestedPackageAndItsApps(
            Int32 packageId,
            CountryCode countryCode,
            Language language,
            String expectedQuery
        )
        {
            // Arrange.
            var url = $"{StoreUrl}/api/packagedetails?packageids={packageId}&{expectedQuery}";
            var handler = CreateHandler(url, SteamResponses.Package, packageId);

            // Act.
            var packageInfo = await CallOnceAsync(
                handler,
                client => client.GetPackageInfoAsync(packageId, countryCode, language)
            );

            // Assert.
            Assert.NotNull(packageInfo);
            Assert.NotNull(packageInfo.Apps);
            Assert.NotNull(packageInfo.Controller);
            Assert.True(packageInfo.Controller.FullGamepad);
            Assert.NotNull(packageInfo.Name);
            Assert.NotNull(packageInfo.PageImage);
            Assert.NotNull(packageInfo.Platforms);
            Assert.NotNull(packageInfo.Price);
            Assert.NotNull(packageInfo.PurchaseText);
            Assert.NotNull(packageInfo.ReleaseDate);
            Assert.NotNull(packageInfo.SmallLogo);
            Assert.Equal(packageId, packageInfo.SteamPackageId);

            var app = Assert.Single(packageInfo.Apps);
            Assert.NotNull(app);
            Assert.True(app.Id > 0);
            Assert.Equal(SteamResponses.PackageAppId, app.Id);
            Assert.NotNull(app.Name);
            Assert.Equal(SteamResponses.PackageAppName, app.Name);
        }

        #endregion

        #region GetReviewsAsync Tests

        [Theory]
        [ClassData(typeof(SteamAppIdCases))]
        public async Task GetReviewsAsync_DefaultFilters_MapsVotesAndAuthorPlayTime(Int32 appId)
        {
            // Arrange.
            const String query = "json=1&filter=all&language=all&review_type=all&purchase_type=all";
            var url = $"{StoreUrl}/appreviews/{appId}?{query}";
            var request = new GetReviewsRequest(appId);
            var handler = CreateHandler(url, SteamResponses.Reviews);

            // Act.
            var reviewsResponse = await CallOnceAsync(handler, client => client.GetReviewsAsync(request));

            // Assert.
            Assert.NotNull(reviewsResponse);
            Assert.NotNull(reviewsResponse.QuerySummary);
            Assert.NotNull(reviewsResponse.Reviews);

            Assert.NotEmpty(reviewsResponse.Reviews);
            Assert.All(reviewsResponse.Reviews, AssertReview);
        }

        #endregion

        #region GetSteamAppAsync Tests

        [Theory]
        [ClassData(typeof(SteamAppDetailsCases))]
        public async Task GetSteamAppAsync_WithLocale_MapsGameDetailsAndSystemRequirements(
            Int32 appId,
            CountryCode countryCode,
            Language language,
            String expectedQuery
        )
        {
            // Arrange.
            var url = $"{StoreUrl}/api/appdetails?appids={appId}&{expectedQuery}";
            var handler = CreateHandler(url, SteamResponses.AppDetails, appId);

            // Act.
            var steamApp = await CallOnceAsync(
                handler,
                client => client.GetSteamAppAsync(appId, countryCode, language)
            );

            // Assert.
            Assert.NotNull(steamApp);
            Assert.NotNull(steamApp.Name);
            Assert.True(steamApp.RequiredAge >= 0);
            Assert.Equal(SteamResponses.RequiredAge, steamApp.RequiredAge);
            Assert.Equal(appId, steamApp.SteamAppId);
            Assert.NotNull(steamApp.Type);
            Assert.Equal(SteamResponses.AppType, steamApp.Type);

            AssertSystemRequirements(steamApp);
            AssertStorePage(steamApp);
            AssertGameMetadata(steamApp);
        }

        #endregion

        #region Helper Methods

        private static StubHttpMessageHandler CreateHandler(String url, String response, Int32? id = null)
        {
            var json = id.HasValue ? SteamResponses.WithId(response, id.Value) : response;
            return new StubHttpMessageHandler(url, json);
        }

        private static async Task<T> CallOnceAsync<T>(
            StubHttpMessageHandler handler,
            Func<SteamApiClient, Task<T>> call
        )
        {
            var config = new SteamApiConfig
            {
                SteamPoweredBaseUrl = ApiUrl,
                SteamStoreBaseUrl = StoreUrl,
                RetryAttempts = 0,
            };
            using (var client = new SteamApiClient(config, handler))
            {
                var result = await call(client);
                Assert.Equal(1, handler.CallCount);
                return result;
            }
        }

        private static void AssertCatalogApp(SteamAppBriefInfo app, Int32 expectedId, String expectedName)
        {
            Assert.NotNull(app);
            Assert.True(app.AppId > 0);
            Assert.Equal(expectedId, app.AppId);
            Assert.NotNull(app.Name);
            Assert.Equal(expectedName, app.Name);
        }

        private static void AssertSystemRequirements(SteamApp steamApp)
        {
            Assert.NotNull(steamApp.PcRequirements);
            Assert.Equal(SteamResponses.MinimumPcRequirements, steamApp.PcRequirements.Minimum);
            Assert.Null(steamApp.MacRequirements);
            Assert.NotNull(steamApp.Platforms);
            Assert.Equal(ControllerSupport.Partial, steamApp.ControllerSupport);
        }

        private static void AssertStorePage(SteamApp steamApp)
        {
            Assert.NotNull(steamApp.AboutTheGame);
            Assert.NotNull(steamApp.Background);
            Assert.NotNull(steamApp.DetailedDescription);
            Assert.NotNull(steamApp.HeaderImage);
            Assert.NotNull(steamApp.Movies);
            Assert.NotEmpty(steamApp.Movies);
            Assert.NotNull(steamApp.Screenshots);
            Assert.NotEmpty(steamApp.Screenshots);
            Assert.NotNull(steamApp.ShortDescription);
            Assert.NotNull(steamApp.Website);
        }

        private static void AssertGameMetadata(SteamApp steamApp)
        {
            Assert.NotNull(steamApp.Achievements);
            Assert.NotNull(steamApp.Categories);
            Assert.NotEmpty(steamApp.Categories);
            Assert.NotNull(steamApp.Developers);
            Assert.NotEmpty(steamApp.Developers);
            Assert.NotNull(steamApp.DLC);
            Assert.NotNull(steamApp.Genres);
            Assert.NotEmpty(steamApp.Genres);
            Assert.NotNull(steamApp.PackageGroups);
            Assert.NotNull(steamApp.Packages);
            Assert.NotNull(steamApp.Publishers);
            Assert.NotEmpty(steamApp.Publishers);
            Assert.NotNull(steamApp.Recommendations);
            Assert.NotNull(steamApp.ReleaseDate);
            Assert.NotNull(steamApp.SupportedLanguages);
            Assert.NotNull(steamApp.SupportInfo);
        }

        private static void AssertReview(Review review)
        {
            Assert.NotNull(review);
            Assert.NotNull(review.Author);
            Assert.Equal(SteamResponses.RecommendationId, review.RecommendationId);
            Assert.Equal(SteamResponses.AuthorSteamId, review.Author.SteamId);
            Assert.NotNull(review.Comment);
            Assert.True(review.CommentCount >= 0);
            Assert.True(review.VotesFunny >= 0);
            Assert.True(review.VotesUp >= 0);
            Assert.True(review.VotedUp);
            Assert.Equal(SteamResponses.VotesUp, review.VotesUp);
            Assert.Equal(SteamResponses.VotesFunny, review.VotesFunny);
            Assert.Equal(SteamResponses.CommentCount, review.CommentCount);
            AssertUtc(new DateTimeOffset(2021, 1, 1, 0, 1, 0, TimeSpan.Zero), review.Created);
            AssertUtc(new DateTimeOffset(2021, 1, 2, 0, 2, 3, TimeSpan.Zero), review.Updated);
            AssertUtc(new DateTimeOffset(2021, 1, 1, 0, 0, 7, TimeSpan.Zero), review.Author.LastPlayed);
            Assert.Equal(new TimeSpan(3, 3, 0), review.Author.PlayTimeForever);
            Assert.Equal(new TimeSpan(0, 47, 0), review.Author.PlayTimeLastTwoWeeks);
        }

        private static void AssertUtc(DateTimeOffset expected, DateTimeOffset actual)
        {
            Assert.Equal(expected, actual);
            Assert.Equal(TimeSpan.Zero, actual.Offset);
        }

        private static void AssertPlatformApps(SteamAppInfo[] apps, Int32 firstId)
        {
            Assert.NotNull(apps);
            Assert.Equal(SteamResponses.FeaturedAppsPerPlatform, apps.Length);
            AssertFeaturedApps(apps, firstId);
        }

        private static void AssertFeaturedApps(IReadOnlyList<SteamAppInfo> featuredCollection, Int32 firstId)
        {
            Assert.NotEmpty(featuredCollection);
            Assert.Equal(firstId, featuredCollection[0].Id);
            Assert.All(
                featuredCollection,
                featuredApp =>
                {
                    Assert.NotNull(featuredApp);
                    Assert.NotNull(featuredApp.Currency);
                    Assert.NotNull(featuredApp.HeaderImage);
                    Assert.True(featuredApp.Id > 0);
                    Assert.NotNull(featuredApp.LargeCapsuleImage);
                    Assert.NotNull(featuredApp.Name);
                    Assert.NotNull(featuredApp.SmallCapsuleImage);
                    Assert.True(featuredApp.Type >= 0);
                    Assert.Equal(SteamResponses.FeaturedAppType, featuredApp.Type);
                    Assert.Equal(ControllerSupport.Full, featuredApp.ControllerSupport);
                    Assert.Equal(new DateTime(2023, 11, 14, 22, 13, 20, DateTimeKind.Utc), featuredApp.DiscountExpiration);
                    Assert.Equal(DateTimeKind.Utc, featuredApp.DiscountExpiration.Value.Kind);
                }
            );
        }

        #endregion
    }
}
