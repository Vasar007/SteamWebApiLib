using System;
using System.Collections.Generic;
using SteamWebApiLib;

namespace SteamWebApiLibTests.Helpers.Stubs.Http
{
    internal static class RequestClients
    {
        public static SteamClientFixture WithDefaults(String expectedUrl, String response, Int32 appId)
        {
            var json = SteamResponses.WithId(response, appId);
            return new SteamClientFixture(new StubHttpMessageHandler(expectedUrl, json), config: null);
        }

        public static SteamClientFixture ReviewPages(String firstUrl, String nextUrl, String cursor)
        {
            var urls = new Queue<String>(new[] { firstUrl, nextUrl });
            var page = @"{""success"":1,""reviews"":[],""cursor"":""" + cursor + @"""}";
            var handler = new StubHttpMessageHandler(request =>
            {
                StubHttpMessageHandler.AssertUrl(urls.Dequeue(), request);
                return StubHttpMessageHandler.Json(page);
            });
            return new SteamClientFixture(handler, StoreConfig());
        }

        internal static SteamApiConfig StoreConfig()
        {
            return new SteamApiConfig { SteamStoreBaseUrl = SteamClientFixture.StoreUrl };
        }
    }
}
