using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using SteamWebApiLib.Models.BriefInfo;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;
using Xunit;
using static SteamWebApiLib.Tests.Helpers.Stubs.Http.CatalogReply;

namespace SteamWebApiLib.Tests
{
    public sealed class CatalogDeliveryTests
    {
        private const String Catalog = "https://api.steampowered.com/IStoreService/GetAppList/v1/?max_results=50000&include_games=true";
        private const String All = Catalog + "&include_dlc=true&include_software=true&include_videos=true&include_hardware=true";
        private const String Games = Catalog + "&include_dlc=false&include_software=false&include_videos=false&include_hardware=false";
        private const String NextPage = "&last_appid=10";

        public CatalogDeliveryTests()
        {
        }

        [Fact]
        public async Task GetAppListAsync_FilterChangesOnlyOnTheNextLoad()
        {
            using var fixture = new CatalogDeliveryFixture(FirstPageAndSwitchToGames, LastPage, FirstPage, LastPage);

            var all = await fixture.Client.GetAppListAsync();
            var games = await fixture.Client.GetAppListAsync();

            AssertPages(fixture, All, All + NextPage, Games, Games + NextPage);
            AssertComplete(all);
            AssertComplete(games);
        }

        [Fact]
        public async Task GetAppListAsync_ReportsTheRedirectStatusWithoutResponseDetails()
        {
            using var fixture = new CatalogDeliveryFixture(FirstPage, Redirect);

            var error = await Assert.ThrowsAsync<HttpRequestException>(() => fixture.Client.GetAppListAsync());

            AssertFailure(error, HttpStatusCode.Redirect);
            AssertPages(fixture, All, All + NextPage);
        }

        [Fact]
        public async Task GetAppListAsync_ExhaustedSecondPageRetry_ReportsStatusAndRestartsFromTheFirstPage()
        {
            using var fixture = new CatalogDeliveryFixture(FirstPage, Unavailable, Unavailable, FirstPage, LastPage);

            var error = await Assert.ThrowsAsync<HttpRequestException>(() => fixture.Client.GetAppListAsync());
            AssertFailure(error, HttpStatusCode.ServiceUnavailable);
            AssertPages(fixture, All, All + NextPage, All + NextPage);

            var recovered = await fixture.Client.GetAppListAsync();

            AssertPages(fixture, All, All + NextPage, All + NextPage, All, All + NextPage);
            AssertComplete(recovered);
        }

        [Fact]
        public async Task GetAppListAsync_BrokenErrorBody_PreservesRetryAndFinalStatus()
        {
            using var fixture = new CatalogDeliveryFixture(BrokenErrorBody, BrokenErrorBody);

            var error = await Assert.ThrowsAsync<HttpRequestException>(() => fixture.Client.GetAppListAsync());

            AssertFailure(error, HttpStatusCode.ServiceUnavailable);
            AssertPages(fixture, All, All);
        }

        [Fact]
        public async Task GetAppListAsync_CancelDuringSecondPageBody_StopsReading()
        {
            using var fixture = new CatalogDeliveryFixture(FirstPage, CancelBody);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fixture.Client.GetAppListAsync(fixture.Token));

            Assert.True(fixture.Token.IsCancellationRequested);
            AssertPages(fixture, All, All + NextPage);
        }

        [Fact]
        public async Task GetAppListAsync_CancelDuringSecondPageRetry_StopsTheTransportAndTheCaller()
        {
            using var fixture = new CatalogDeliveryFixture(FirstPage, Unavailable, Cancel);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fixture.Client.GetAppListAsync(fixture.Token));

            Assert.True(fixture.TransportCanceled);
            AssertPages(fixture, All, All + NextPage, All + NextPage);
        }

        private static void AssertPages(CatalogDeliveryFixture fixture, params String[] expected)
        {
            Assert.Equal(expected.Length, fixture.Requests.Count);
            for (var index = 0; index < expected.Length; index++)
            {
                StubHttpMessageHandler.AssertUrl(expected[index], fixture.Requests[index]);
            }
        }

        private static void AssertComplete(SteamAppBriefInfoList catalog)
        {
            Assert.NotNull(catalog.Apps);
            Assert.Collection(
                catalog.Apps,
                app => Assert.Equal(10, app?.AppId),
                app => Assert.Equal(20, app?.AppId)
            );
        }

        private static void AssertFailure(HttpRequestException error, HttpStatusCode status)
        {
            Assert.Equal(status, error.StatusCode);
            Assert.DoesNotContain(CatalogDeliveryFixture.Key, error.ToString());
            Assert.DoesNotContain(CatalogDeliveryFixture.PrivateBody, error.ToString());
        }
    }
}
