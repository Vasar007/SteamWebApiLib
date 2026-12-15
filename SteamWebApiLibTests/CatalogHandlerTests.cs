using System;
using System.Net.Http;
using System.Threading.Tasks;
using SteamWebApiLib;
using SteamWebApiLibTests.Helpers.Stubs.Http;
using Xunit;

namespace SteamWebApiLibTests
{
    public sealed class CatalogHandlerTests
    {
        public CatalogHandlerTests()
        {
        }

        [Fact]
        public void CreateWithHandlers_RejectsSharedInnerTransportWithoutTakingOwnership()
        {
            using var inner = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false };
            using var ordinary = new HandlerProbe(inner);
            using var catalog = new HandlerProbe(inner);

            Assert.Throws<ArgumentException>(
                "catalogHandler",
                () => SteamApiClient.CreateWithHandlers(new SteamApiConfig(), ordinary, catalog)
            );
            Assert.False(ordinary.IsDisposed);
            Assert.False(catalog.IsDisposed);
        }

        [Fact]
        public void CreateWithHandlers_RejectsRedirectsBehindDelegatingHandlers()
        {
            using var ordinary = new HttpClientHandler();
            using var catalog = new HandlerProbe(new HttpClientHandler { UseCookies = false });

            Assert.Throws<ArgumentException>(
                "catalogHandler",
                () => SteamApiClient.CreateWithHandlers(new SteamApiConfig(), ordinary, catalog)
            );
            Assert.False(catalog.IsDisposed);
        }

        [Fact]
        public void CreateWithHandlers_RejectsCookiesOnSocketsTransport()
        {
            using var ordinary = new HttpClientHandler();
            using var catalog = new SocketsHttpHandler { AllowAutoRedirect = false };

            Assert.Throws<ArgumentException>(
                "catalogHandler",
                () => SteamApiClient.CreateWithHandlers(new SteamApiConfig(), ordinary, catalog)
            );
        }

        [Fact]
        public void CreateWithHandlers_RejectsCookiesOnHttpClientHandler()
        {
            using var ordinary = new HttpClientHandler();
            using var catalog = new HttpClientHandler { AllowAutoRedirect = false };

            Assert.Throws<ArgumentException>(
                "catalogHandler",
                () => SteamApiClient.CreateWithHandlers(new SteamApiConfig(), ordinary, catalog)
            );
        }

        [Fact]
        public void CreateWithHandlers_RejectsRedirectsOnSocketsTransport()
        {
            using var ordinary = new HttpClientHandler();
            using var catalog = new SocketsHttpHandler { UseCookies = false };

            Assert.Throws<ArgumentException>(
                "catalogHandler",
                () => SteamApiClient.CreateWithHandlers(new SteamApiConfig(), ordinary, catalog)
            );
        }

        [Fact]
        public void CreateWithHandlers_RejectsMissingInnerTransport()
        {
            using var ordinary = new HttpClientHandler();
            using var catalog = new HandlerProbe();

            Assert.Throws<ArgumentException>(
                "catalogHandler",
                () => SteamApiClient.CreateWithHandlers(new SteamApiConfig(), ordinary, catalog)
            );
        }

        [Fact]
        public void Dispose_StillReleasesTheCatalogIfTheOtherHandlerThrows()
        {
            var ordinary = new HandlerProbe(new HttpClientHandler()) { ThrowOnDispose = true };
            var catalog = new HandlerProbe(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
            using var client = SteamApiClient.CreateWithHandlers(new SteamApiConfig(), ordinary, catalog);

            Assert.Throws<InvalidOperationException>(client.Dispose);

            Assert.True(catalog.IsDisposed);
        }

        [Fact]
        public void Dispose_OwnsBothIndependentChains()
        {
            var ordinary = new HandlerProbe(new HttpClientHandler());
            var catalog = new HandlerProbe(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false });

            using (SteamApiClient.CreateWithHandlers(new SteamApiConfig(), ordinary, catalog))
            {
                Assert.False(ordinary.IsDisposed);
                Assert.False(catalog.IsDisposed);
            }

            Assert.True(ordinary.IsDisposed);
            Assert.True(catalog.IsDisposed);
        }

        [Fact]
        public async Task GetAppListAsync_RejectsRedirectsEnabledAfterConstructionBeforeSending()
        {
            var transport = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false };
            var catalog = new HandlerProbe(transport);
            var config = new SteamApiConfig { ApiKey = new String('A', 32) };
            using var client = SteamApiClient.CreateWithHandlers(config, new HttpClientHandler(), catalog);
            transport.AllowAutoRedirect = true;

            await Assert.ThrowsAsync<ArgumentException>("catalogHandler", () => client.GetAppListAsync());
        }
    }
}
