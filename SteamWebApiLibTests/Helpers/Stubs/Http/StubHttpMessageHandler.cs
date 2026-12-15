using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace SteamWebApiLibTests.Helpers.Stubs.Http
{
    internal sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Uri _expectedUri;
        private readonly String _json;

        public Int32 CallCount { get; private set; }

        public StubHttpMessageHandler(String expectedUrl, String json)
        {
            _expectedUri = new Uri(expectedUrl);
            _json = json;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            CallCount++;
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal(_expectedUri.GetLeftPart(UriPartial.Path), request.RequestUri.GetLeftPart(UriPartial.Path));
            Assert.Equal(GetParameters(_expectedUri), GetParameters(request.RequestUri));
            Assert.Empty(request.RequestUri.Fragment);

            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_json, Encoding.UTF8, "application/json"),
            };
            return Task.FromResult(response);
        }

        private static String[] GetParameters(Uri uri)
        {
            var query = uri.GetComponents(UriComponents.Query, UriFormat.UriEscaped);
            return query.Split('&').OrderBy(value => value, StringComparer.Ordinal).ToArray();
        }
    }
}
