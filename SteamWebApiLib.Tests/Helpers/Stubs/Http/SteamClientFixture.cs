using System;
using System.Net.Http;
using System.Threading.Tasks;
using SteamWebApiLib;

namespace SteamWebApiLib.Tests.Helpers.Stubs.Http
{
    internal sealed class SteamClientFixture : IDisposable
    {
        public const String ApiUrl = "https://api.invalid";
        public const String StoreUrl = "https://store.invalid";

        private readonly StubHttpMessageHandler _handler;

        public SteamApiClient Client { get; }

        public Int32 CallCount
        {
            get { return _handler.CallCount; }
        }

        internal SteamClientFixture(StubHttpMessageHandler handler, SteamApiConfig? config)
            : this(handler, StubHttpMessageHandler.Unexpected(), handler, config)
        {
        }

        private SteamClientFixture(
            StubHttpMessageHandler store,
            StubHttpMessageHandler catalog,
            StubHttpMessageHandler expected,
            SteamApiConfig? config
        )
        {
            _handler = expected;
            Client = SteamApiClient.CreateWithHandlers(config ?? new SteamApiConfig(), store, catalog);
        }

        public static SteamClientFixture ForResponse(String expectedUrl, String response, Int32? id = null)
        {
            var json = id.HasValue ? SteamResponses.WithId(response, id.Value) : response;
            var config = new SteamApiConfig
            {
                SteamPoweredBaseUrl = ApiUrl,
                SteamStoreBaseUrl = StoreUrl,
                RetryAttempts = 0,
            };
            return new SteamClientFixture(new StubHttpMessageHandler(expectedUrl, json), config);
        }

        public static SteamClientFixture ForCatalog(
            String expectedUrl,
            String response,
            String key,
            Task? headersReady = null
        )
        {
            var config = new SteamApiConfig { ApiKey = key };
            var catalog = new StubHttpMessageHandler(expectedUrl, response)
            {
                HeadersReady = headersReady ?? Task.CompletedTask,
            };
            return new SteamClientFixture(StubHttpMessageHandler.Unexpected(), catalog, catalog, config);
        }

        /// <summary>
        /// Every transport sends the headers and never the body.
        /// </summary>
        public static SteamClientFixture ForUnfinishedBodies(TimeSpan timeout)
        {
            var config = new SteamApiConfig { ApiKey = CatalogFixture.TestKey, Timeout = timeout };
            return new SteamClientFixture(CreateHandler(), CreateHandler(), StubHttpMessageHandler.Unexpected(), config);

            static StubHttpMessageHandler CreateHandler()
            {
                return new StubHttpMessageHandler(request => new HttpResponseMessage { Content = new PendingContent("{}") });
            }
        }

        public void Dispose()
        {
            // The client owns the handler after construction.
            Client.Dispose();
        }
    }
}
