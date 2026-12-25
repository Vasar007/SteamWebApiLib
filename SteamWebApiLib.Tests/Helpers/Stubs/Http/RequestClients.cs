using System;
using System.Collections.Generic;
using SteamWebApiLib;
using Xunit;

namespace SteamWebApiLib.Tests.Helpers.Stubs.Http
{
    internal static class RequestClients
    {
        public static SteamClientFixture WithDefaults(String expectedUrl, String response, Int32 appId)
        {
            var json = SteamResponses.WithId(response, appId);
            return new SteamClientFixture(new StubHttpMessageHandler(expectedUrl, json), config: null);
        }

        public static SteamClientFixture StorePages(Int32 appId, out IReadOnlyList<String> queries)
        {
            var recorded = new List<String>();
            queries = recorded;
            var replies = new Queue<String>(new[]
            {
                SteamResponses.WithId(SteamResponses.AppDetails, appId),
                SteamResponses.WithId(SteamResponses.Package, appId),
                SteamResponses.FeaturedApps,
                SteamResponses.FeaturedCategories,
            });
            var handler = new StubHttpMessageHandler(request =>
            {
                Assert.NotNull(request.RequestUri);
                recorded.Add(request.RequestUri.Query.TrimStart('?'));
                return StubHttpMessageHandler.Json(replies.Dequeue());
            });
            return new SteamClientFixture(handler, StoreConfig());
        }

        public static SteamClientFixture WithBasePath(String basePath, String response, out IReadOnlyList<String> addresses)
        {
            var recorded = new List<String>();
            addresses = recorded;
            var config = new SteamApiConfig
            {
                SteamPoweredBaseUrl = SteamClientFixture.ApiUrl + basePath,
                SteamStoreBaseUrl = SteamClientFixture.StoreUrl + basePath,
            };
            var handler = new StubHttpMessageHandler(request =>
            {
                Assert.NotNull(request.RequestUri);
                recorded.Add(request.RequestUri.GetLeftPart(UriPartial.Path));
                return StubHttpMessageHandler.Json(response);
            });
            return new SteamClientFixture(handler, config);
        }

        private static SteamApiConfig StoreConfig()
        {
            return new SteamApiConfig { SteamStoreBaseUrl = SteamClientFixture.StoreUrl };
        }
    }
}
