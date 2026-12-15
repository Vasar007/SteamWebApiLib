using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;
using SteamWebApiLib;
using SteamWebApiLib.Models.BriefInfo;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Models.Common;
using SteamWebApiLibTests.Helpers.Stubs.Http;

namespace SteamWebApiLibTests
{
    public class SteamApiClientTests
    {
        private const String ApiUrl = "https://api.invalid";
        private const String StoreUrl = "https://store.invalid";
        private const Int32 TeamFortress = 440;
        private const Int32 Witcher = 292030;
        private const Int32 MortalKombat = 976310;
        private const Int32 DontStarvePackage = 68179;

        public SteamApiClientTests()
        {
        }

        [Fact]
        public void PublicClientCanStartAndStopWithoutARequest()
        {
            new SteamApiClient().Dispose();
            new SteamApiClient(new SteamApiConfig()).Dispose();
        }

        #region GetAppListAsync Tests

        [Fact]
        public async Task TestGetAppList()
        {
            // Arrange.
            var handler = new StubHttpMessageHandler(StoreCatalogTests.CatalogUrl, SteamResponses.AppList);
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

            Assert.NotEmpty(appList.Apps);
            Assert.All(appList.Apps, app =>
            {
                Assert.NotNull(app);
                Assert.True(app.AppId > 0);
                Assert.NotNull(app.Name);
            });
        }

        #endregion

        #region GetAppNewsAsync Tests

        [Theory]
        [InlineData(TeamFortress)]
        [InlineData(Witcher)]
        [InlineData(MortalKombat)]
        public async Task TestGetAppNews(Int32 appId)
        {
            // Arrange.
            var url = $"{ApiUrl}/ISteamNews/GetNewsForApp/v0002/?format=json&appid={appId}";
            var json = SteamResponses.WithId(SteamResponses.News, appId);
            var request = new GetNewsRequest(appId);

            // Act.
            var appNews = await CallAsync(url, json, client => client.GetAppNewsAsync(request));

            // Assert.
            Assert.NotNull(appNews);
            Assert.Equal(appId, appNews.AppId);
            Assert.NotNull(appNews.NewsItems);

            Assert.NotEmpty(appNews.NewsItems);
            Assert.All(appNews.NewsItems, newsItem =>
            {
                Assert.NotNull(newsItem);
                Assert.Equal(123L, newsItem.Gid);
                Assert.True(newsItem.AppId > 0);
                Assert.Equal(appId, newsItem.AppId);
                AssertUtc(new DateTimeOffset(2020, 9, 13, 12, 26, 40, TimeSpan.Zero), newsItem.Date);
                Assert.NotNull(newsItem.Author);
                Assert.NotNull(newsItem.Contents);
                Assert.NotNull(newsItem.FeedLabel);
                Assert.NotNull(newsItem.FeedName);
                Assert.NotNull(newsItem.Title);
                Assert.NotNull(newsItem.Url);
            });
        }

        #endregion

        #region GetFeaturedAppsAsync Tests

        [Theory]
        [InlineData(CountryCode.USA, Language.English)]
        [InlineData(CountryCode.Germany, Language.German)]
        public async Task TestGetFeaturedApps(CountryCode countryCode, Language language)
        {
            // Arrange.
            var url = $"{StoreUrl}/api/featured?{GetLocale(countryCode, language)}";

            // Act.
            var featuredApps = await CallAsync(
                url,
                SteamResponses.FeaturedApps,
                client => client.GetFeaturedAppsAsync(countryCode, language)
            );

            // Assert.
            Assert.NotNull(featuredApps);
            Assert.NotNull(featuredApps.FeaturedLinux);
            Assert.NotNull(featuredApps.FeaturedMac);
            Assert.NotNull(featuredApps.FeaturedWin);
            Assert.NotNull(featuredApps.LargeCapsules);
            Assert.NotNull(featuredApps.Layout);

            const Int32 featuredAppsCount = SteamResponses.FeaturedAppsPerPlatform;
            Assert.Equal(featuredAppsCount, featuredApps.FeaturedLinux.Length);
            Assert.Equal(featuredAppsCount, featuredApps.FeaturedMac.Length);
            Assert.Equal(featuredAppsCount, featuredApps.FeaturedWin.Length);

            AssertFeaturedApps(featuredApps.FeaturedLinux, 100);
            AssertFeaturedApps(featuredApps.FeaturedMac, 200);
            AssertFeaturedApps(featuredApps.FeaturedWin, 300);
        }

        #endregion

        #region GetFeaturedCategoriesAsync Tests

        [Fact]
        public async Task TestGetFeaturedCategories()
        {
            // Arrange.
            const String url = StoreUrl + "/api/featuredcategories";

            // Act.
            var featuredCategories = await CallAsync(
                url,
                SteamResponses.FeaturedCategories,
                client => client.GetFeaturedCategoriesAsync()
            );

            // Assert.
            Assert.NotNull(featuredCategories);
            Assert.NotNull(featuredCategories.ComingSoon);
            Assert.NotNull(featuredCategories.Genres);
            Assert.NotNull(featuredCategories.NewReleases);
            Assert.NotNull(featuredCategories.Specials);
            Assert.NotNull(featuredCategories.TopSellers);
            Assert.NotNull(featuredCategories.TrailerSlideshow);

            AssertFeaturedApps(featuredCategories.ComingSoon.Items, 101);
            AssertFeaturedApps(featuredCategories.NewReleases.Items, 102);
            AssertFeaturedApps(featuredCategories.Specials.Items, 103);
            AssertFeaturedApps(featuredCategories.TopSellers.Items, 104);
            Assert.Equal("Genres", featuredCategories.Genres.Name);
            Assert.Equal("Trailers", featuredCategories.TrailerSlideshow.Name);
        }

        #endregion

        #region GetPackageInfoAsync Tests

        [Theory]
        [InlineData(DontStarvePackage, CountryCode.USA, Language.English)]
        [InlineData(DontStarvePackage, CountryCode.Germany, Language.German)]
        public async Task TestGetPackageInfo(Int32 packageId, CountryCode countryCode, Language language)
        {
            // Arrange.
            var url = $"{StoreUrl}/api/packagedetails?packageids={packageId}&{GetLocale(countryCode, language)}";
            var json = SteamResponses.WithId(SteamResponses.Package, packageId);

            // Act.
            var packageInfo = await CallAsync(
                url,
                json,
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

            Assert.NotEmpty(packageInfo.Apps);
            Assert.All(packageInfo.Apps, app =>
            {
                Assert.NotNull(app);
                Assert.True(app.Id > 0);
                Assert.NotNull(app.Name);
            });
        }

        #endregion

        #region GetReviewsAsync Tests

        [Theory]
        [InlineData(TeamFortress)]
        [InlineData(Witcher)]
        [InlineData(MortalKombat)]
        public async Task TestGetReviewsInfo(Int32 appId)
        {
            // Arrange.
            const String query = "json=1&filter=all&language=all&review_type=all&purchase_type=all";
            var url = $"{StoreUrl}/appreviews/{appId}?{query}";
            var request = new GetReviewsRequest(appId);

            // Act.
            var reviewsResponse = await CallAsync(
                url,
                SteamResponses.Reviews,
                client => client.GetReviewsAsync(request)
            );

            // Assert.
            Assert.NotNull(reviewsResponse);
            Assert.NotNull(reviewsResponse.QuerySummary);
            Assert.NotNull(reviewsResponse.Reviews);

            Assert.NotEmpty(reviewsResponse.Reviews);
            Assert.All(reviewsResponse.Reviews, review =>
            {
                Assert.NotNull(review);
                Assert.NotNull(review.Author);
                Assert.Equal(8123, review.RecommendationId);
                Assert.Equal(76561198000012345UL, review.Author.SteamId);
                Assert.NotNull(review.Comment);
                Assert.True(review.CommentCount >= 0);
                Assert.True(review.VotesFunny >= 0);
                Assert.True(review.VotesUp >= 0);
                Assert.True(review.VotedUp);
                Assert.Equal(3, review.VotesUp);
                Assert.Equal(2, review.VotesFunny);
                Assert.Equal(1, review.CommentCount);
                AssertUtc(new DateTimeOffset(2021, 1, 1, 0, 1, 0, TimeSpan.Zero), review.Created);
                AssertUtc(new DateTimeOffset(2021, 1, 2, 0, 2, 3, TimeSpan.Zero), review.Updated);
                AssertUtc(new DateTimeOffset(2021, 1, 1, 0, 0, 7, TimeSpan.Zero), review.Author.LastPlayed);
                Assert.Equal(new TimeSpan(3, 3, 0), review.Author.PlayTimeForever);
                Assert.Equal(new TimeSpan(0, 47, 0), review.Author.PlayTimeLastTwoWeeks);
            });
        }

        #endregion

        #region GetSteamAppAsync Tests

        [Theory]
        [InlineData(TeamFortress, CountryCode.USA, Language.English)]
        [InlineData(TeamFortress, CountryCode.Germany, Language.German)]
        [InlineData(Witcher, CountryCode.USA, Language.English)]
        [InlineData(Witcher, CountryCode.Germany, Language.German)]
        [InlineData(MortalKombat, CountryCode.USA, Language.English)]
        [InlineData(MortalKombat, CountryCode.Germany, Language.German)]
        public async Task TestGetSteamApp(Int32 appId, CountryCode countryCode, Language language)
        {
            // Arrange.
            var url = $"{StoreUrl}/api/appdetails?appids={appId}&{GetLocale(countryCode, language)}";
            var json = SteamResponses.WithId(SteamResponses.AppDetails, appId);

            // Act.
            var steamApp = await CallAsync(
                url,
                json,
                client => client.GetSteamAppAsync(appId, countryCode, language)
            );

            // Assert.
            Assert.NotNull(steamApp);
            Assert.NotNull(steamApp.AboutTheGame);
            Assert.NotNull(steamApp.Achievements);
            Assert.NotNull(steamApp.Background);
            Assert.NotNull(steamApp.Categories);
            Assert.NotEmpty(steamApp.Categories);
            Assert.NotNull(steamApp.DetailedDescription);
            Assert.NotNull(steamApp.Developers);
            Assert.NotEmpty(steamApp.Developers);
            Assert.NotNull(steamApp.DLC);
            Assert.NotNull(steamApp.Genres);
            Assert.NotEmpty(steamApp.Genres);
            Assert.NotNull(steamApp.HeaderImage);
            Assert.NotNull(steamApp.Movies);
            Assert.NotEmpty(steamApp.Movies);
            Assert.NotNull(steamApp.Name);
            Assert.NotNull(steamApp.PackageGroups);
            Assert.NotNull(steamApp.Packages);
            Assert.NotNull(steamApp.PcRequirements);
            Assert.Equal("4 GB RAM", steamApp.PcRequirements.Minimum);
            Assert.Null(steamApp.MacRequirements);
            Assert.NotNull(steamApp.Platforms);
            Assert.NotNull(steamApp.Publishers);
            Assert.NotEmpty(steamApp.Publishers);
            Assert.NotNull(steamApp.Recommendations);
            Assert.NotNull(steamApp.ReleaseDate);
            Assert.True(steamApp.RequiredAge >= 0);
            Assert.Equal(12, steamApp.RequiredAge);
            Assert.NotNull(steamApp.Screenshots);
            Assert.NotEmpty(steamApp.Screenshots);
            Assert.NotNull(steamApp.ShortDescription);
            Assert.Equal(appId, steamApp.SteamAppId);
            Assert.NotNull(steamApp.SupportedLanguages);
            Assert.NotNull(steamApp.SupportInfo);
            Assert.NotNull(steamApp.Type);
            Assert.Equal("game", steamApp.Type);
            Assert.Equal(ControllerSupport.Partial, steamApp.ControllerSupport);
            Assert.NotNull(steamApp.Website);
        }

        #endregion

        #region Helper Methods

        private static async Task<T> CallAsync<T>(String url, String json, Func<SteamApiClient, Task<T>> call)
        {
            var config = new SteamApiConfig
            {
                SteamPoweredBaseUrl = ApiUrl,
                SteamStoreBaseUrl = StoreUrl,
                RetryAttempts = 0,
            };
            var handler = new StubHttpMessageHandler(url, json);
            using (var client = new SteamApiClient(config, handler))
            {
                var result = await call(client);
                Assert.Equal(1, handler.CallCount);
                return result;
            }
        }

        private static String GetLocale(CountryCode countryCode, Language language)
        {
            if (countryCode == CountryCode.USA && language == Language.English)
            {
                return "cc=US&l=english";
            }
            if (countryCode == CountryCode.Germany && language == Language.German)
            {
                return "cc=DE&l=german";
            }
            throw new ArgumentException("The test needs an expected query for this country and language.");
        }

        private static void AssertUtc(DateTimeOffset expected, DateTimeOffset actual)
        {
            Assert.Equal(expected, actual);
            Assert.Equal(TimeSpan.Zero, actual.Offset);
        }

        private static void AssertFeaturedApps(IReadOnlyList<SteamAppInfo> featuredCollection, Int32 firstId)
        {
            Assert.NotEmpty(featuredCollection);
            Assert.Equal(firstId, featuredCollection[0].Id);
            Assert.All(featuredCollection, featuredApp =>
            {
                Assert.NotNull(featuredApp);
                Assert.NotNull(featuredApp.Currency);
                Assert.NotNull(featuredApp.HeaderImage);
                Assert.True(featuredApp.Id > 0);
                Assert.NotNull(featuredApp.LargeCapsuleImage);
                Assert.NotNull(featuredApp.Name);
                Assert.NotNull(featuredApp.SmallCapsuleImage);
                Assert.True(featuredApp.Type >= 0);
                Assert.Equal(1, featuredApp.Type);
                Assert.Equal(ControllerSupport.Full, featuredApp.ControllerSupport);
                Assert.Equal(new DateTime(2023, 11, 14, 22, 13, 20, DateTimeKind.Utc), featuredApp.DiscountExpiration);
                Assert.Equal(DateTimeKind.Utc, featuredApp.DiscountExpiration.Value.Kind);
            });
        }

        #endregion
    }
}
