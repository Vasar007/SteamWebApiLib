using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using SteamWebApiLib;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;
using Xunit;
using static SteamWebApiLib.Tests.Helpers.Stubs.Http.CatalogHandlerFixture;

namespace SteamWebApiLib.Tests
{
    public sealed class CatalogHandlerTests
    {
        public CatalogHandlerTests()
        {
        }

        [Fact]
        public void CreateWithHandlers_RejectsNullArguments()
        {
            using var ordinary = CreateOrdinaryTransport();
            using var catalog = CreateCatalogTransport();

            Assert.Throws<ArgumentNullException>("config", () => SteamApiClient.CreateWithHandlers(null!, ordinary, catalog));
            Assert.Throws<ArgumentNullException>("handler", () => SteamApiClient.CreateWithHandlers(CreateConfig(), null!, catalog));
            Assert.Throws<ArgumentNullException>("catalogHandler", () => SteamApiClient.CreateWithHandlers(CreateConfig(), ordinary, null!));
        }

        [Fact]
        public void CreateWithHandlers_RejectsSharedInnerTransportWithoutTakingOwnership()
        {
            using var inner = CreateCatalogTransport();
            using var ordinary = new HandlerProbe(inner);
            using var catalog = new HandlerProbe(inner);

            Assert.Throws<ArgumentException>(
                "catalogHandler",
                () => SteamApiClient.CreateWithHandlers(CreateConfig(), ordinary, catalog)
            );
            Assert.False(ordinary.IsDisposed);
            Assert.False(catalog.IsDisposed);
        }

        [Fact]
        public void CreateWithHandlers_RejectsRedirectsBehindDelegatingHandlers()
        {
            using var ordinary = CreateOrdinaryTransport();
            using var catalog = new HandlerProbe(new HttpClientHandler { AllowAutoRedirect = true, UseCookies = false });

            Assert.Throws<ArgumentException>(
                "catalogHandler",
                () => SteamApiClient.CreateWithHandlers(CreateConfig(), ordinary, catalog)
            );
            Assert.False(catalog.IsDisposed);
        }

        [Fact]
        public void CreateWithHandlers_RejectsCookiesOnSocketsTransport()
        {
            using var ordinary = CreateOrdinaryTransport();
            using var catalog = new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = true };

            Assert.Throws<ArgumentException>(
                "catalogHandler",
                () => SteamApiClient.CreateWithHandlers(CreateConfig(), ordinary, catalog)
            );
        }

        [Fact]
        public void CreateWithHandlers_RejectsCookiesOnHttpClientHandler()
        {
            using var ordinary = CreateOrdinaryTransport();
            using var catalog = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = true };

            Assert.Throws<ArgumentException>(
                "catalogHandler",
                () => SteamApiClient.CreateWithHandlers(CreateConfig(), ordinary, catalog)
            );
        }

        [Fact]
        public void CreateWithHandlers_RejectsRedirectsOnSocketsTransport()
        {
            using var ordinary = CreateOrdinaryTransport();
            using var catalog = new SocketsHttpHandler { AllowAutoRedirect = true, UseCookies = false };

            Assert.Throws<ArgumentException>(
                "catalogHandler",
                () => SteamApiClient.CreateWithHandlers(CreateConfig(), ordinary, catalog)
            );
        }

        [Fact]
        public void CreateWithHandlers_RejectsMissingInnerTransport()
        {
            using var ordinary = CreateOrdinaryTransport();
            using var catalog = new HandlerProbe();

            Assert.Throws<ArgumentException>(
                "catalogHandler",
                () => SteamApiClient.CreateWithHandlers(CreateConfig(), ordinary, catalog)
            );
        }

        [Fact]
        public void Dispose_StillReleasesTheCatalogIfTheOtherHandlerThrows()
        {
            var ordinary = new HandlerProbe(CreateOrdinaryTransport()) { ThrowOnDispose = true };
            var catalog = new HandlerProbe(CreateCatalogTransport());
            using var client = CreateClient(ordinary, catalog);

            Assert.Throws<InvalidOperationException>(client.Dispose);

            Assert.True(catalog.IsDisposed);
        }

        [Fact]
        public async Task Dispose_ReleasesBothHandlersIfACancellationCallbackThrows()
        {
            var content = new PendingContent("{}") { ThrowOnCancel = true };
            var ordinary = new HandlerProbe(CreateOrdinaryTransport()) { Respond = () => new HttpResponseMessage { Content = content } };
            var catalog = new HandlerProbe(CreateCatalogTransport());
            using var client = CreateClient(ordinary, catalog);
            var pending = client.GetFeaturedAppsAsync();

            Assert.Throws<AggregateException>(client.Dispose);

            Assert.True(ordinary.IsDisposed);
            Assert.True(catalog.IsDisposed);
            await Assert.ThrowsAsync<TaskCanceledException>(() => pending);
        }

        [Fact]
        public void Dispose_OwnsBothIndependentChains()
        {
            var ordinary = new HandlerProbe(CreateOrdinaryTransport());
            var catalog = new HandlerProbe(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false });

            using (CreateClient(ordinary, catalog))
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
            using var client = CreateClientWithMutableTransport(out var transport);
            transport.AllowAutoRedirect = true;

            await Assert.ThrowsAsync<ArgumentException>("catalogHandler", () => client.GetAppListAsync());
        }

        [Fact]
        public async Task GetAppListAsync_RejectsRedirectsEnabledBeforeARetry()
        {
            var transport = CreateCatalogTransport();
            var catalog = new HandlerProbe(transport)
            {
                Respond = () =>
                {
                    transport.AllowAutoRedirect = true;
                    return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
                },
            };
            using var client = CreateClient(CreateOrdinaryTransport(), catalog);

            await Assert.ThrowsAsync<ArgumentException>("catalogHandler", () => client.GetAppListAsync());
            Assert.Equal(1, catalog.CallCount);
        }
    }
}
