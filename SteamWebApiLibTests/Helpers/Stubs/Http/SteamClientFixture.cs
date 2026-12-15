using System;
using SteamWebApiLib;

namespace SteamWebApiLibTests.Helpers.Stubs.Http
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
        {
            _handler = handler;
            try
            {
                Client = new SteamApiClient(config, handler);
            }
            catch
            {
                handler.Dispose();
                throw;
            }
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

        public static SteamClientFixture ForCatalog(String expectedUrl, String response, String key)
        {
            var config = new SteamApiConfig { ApiKey = key };
            return new SteamClientFixture(new StubHttpMessageHandler(expectedUrl, response), config);
        }

        public void Dispose()
        {
            // The client owns the handler after construction.
            Client.Dispose();
        }
    }
}
