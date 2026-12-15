using System;
using System.Collections.Generic;

namespace SteamWebApiLibTests.Helpers.Stubs.Http
{
    internal sealed class StoreQueryRecorder
    {
        private readonly List<String> _queries = new List<String>();

        public IReadOnlyList<String> Queries
        {
            get { return _queries; }
        }

        public StoreQueryRecorder()
        {
        }

        public SteamClientFixture ForAppAndStorePages(Int32 appId)
        {
            var replies = new Queue<String>(new[]
            {
                SteamResponses.WithId(SteamResponses.AppDetails, appId),
                SteamResponses.WithId(SteamResponses.Package, appId),
                SteamResponses.FeaturedApps,
                SteamResponses.FeaturedCategories,
            });
            var handler = new StubHttpMessageHandler(request =>
            {
                _queries.Add(request.RequestUri.Query.TrimStart('?'));
                return StubHttpMessageHandler.Json(replies.Dequeue());
            });
            return new SteamClientFixture(handler, RequestClients.StoreConfig());
        }
    }
}
