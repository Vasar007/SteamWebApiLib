using System;
using System.Collections.Generic;
using System.Net;
using Newtonsoft.Json.Linq;
using SteamWebApiLib;
using Xunit;

namespace SteamWebApiLib.Tests.Helpers.Stubs.Http
{
    internal sealed class ReviewsFixture : IDisposable
    {
        private const String InputPrefix = "?input_json=";

        private readonly SteamClientFixture _fixture;
        private readonly List<JToken> _inputs = new List<JToken>();

        public SteamApiClient Client => _fixture.Client;
        public IReadOnlyList<JToken> Inputs => _inputs;

        public ReviewsFixture(params String[] pages)
        {
            var pending = new Queue<String>(pages);
            var handler = new StubHttpMessageHandler(request =>
            {
                var url = request.RequestUri;
                Assert.NotNull(url);
                Assert.Equal("https://api.steampowered.com/IUserReviewsService/GetAppReviews/v1/", url.GetLeftPart(UriPartial.Path));
                Assert.StartsWith(InputPrefix, url.Query);
                Assert.DoesNotContain('&', url.Query);
                _inputs.Add(JToken.Parse(WebUtility.UrlDecode(url.Query.Substring(InputPrefix.Length))));
                return StubHttpMessageHandler.Json(pending.Dequeue());
            });
            _fixture = new SteamClientFixture(handler, config: null);
        }

        public void Dispose()
        {
            _fixture.Dispose();
        }
    }
}
