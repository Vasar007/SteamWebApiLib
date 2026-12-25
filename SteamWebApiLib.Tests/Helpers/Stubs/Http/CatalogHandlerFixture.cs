using System.Net.Http;
using SteamWebApiLib;

namespace SteamWebApiLib.Tests.Helpers.Stubs.Http
{
    internal static class CatalogHandlerFixture
    {
        public static SteamApiConfig CreateConfig() => new() { ApiKey = CatalogDeliveryFixture.Key, RetryAttempts = 1, RetryBackoffExponent = 0 };

        public static HttpClientHandler CreateOrdinaryTransport() => new();

        public static HttpClientHandler CreateCatalogTransport() =>
            new() { AllowAutoRedirect = false, UseCookies = false };

        public static SteamApiClient CreateClientWithMutableTransport(out HttpClientHandler transport)
        {
            transport = CreateCatalogTransport();
            return CreateClient(CreateOrdinaryTransport(), new HandlerProbe(transport));
        }

        public static SteamApiClient CreateClient(HttpMessageHandler ordinary, HandlerProbe catalog)
        {
            try
            {
                return SteamApiClient.CreateWithHandlers(CreateConfig(), ordinary, catalog);
            }
            catch
            {
                catalog.Dispose();
                ordinary.Dispose();
                throw;
            }
        }
    }
}
