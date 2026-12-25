using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace SteamWebApiLib.Tests.Helpers.Stubs.Http
{
    internal sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> _respond;

        public Int32 CallCount { get; private set; }

        public Boolean IsDisposed { get; private set; }

        public Task HeadersReady { get; init; } = Task.CompletedTask;

        public StubHttpMessageHandler(String expectedUrl, String json)
        {
            _respond = (request, token) =>
            {
                AssertUrl(expectedUrl, request);
                return Json(json);
            };
        }

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
            : this((request, token) => respond(request))
        {
        }

        public StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> respond)
        {
            _respond = respond;
        }

        /// <summary>
        /// Fills the transport that a test does not expect the client to use.
        /// </summary>
        public static StubHttpMessageHandler Unexpected()
        {
            return new StubHttpMessageHandler(request => throw new InvalidOperationException("Unexpected request: " + request.RequestUri));
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            CallCount++;
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.NotNull(request.RequestUri);
            Assert.Empty(request.RequestUri.Fragment);
            await HeadersReady.ConfigureAwait(false);
            return _respond(request, cancellationToken);
        }

        protected override void Dispose(Boolean disposing)
        {
            IsDisposed = true;
            base.Dispose(disposing);
        }

        public static void AssertUrl(String expectedUrl, HttpRequestMessage request)
        {
            var expectedUri = new Uri(expectedUrl);
            Assert.NotNull(request.RequestUri);
            Assert.Equal(expectedUri.GetLeftPart(UriPartial.Path), request.RequestUri.GetLeftPart(UriPartial.Path));
            Assert.Equal(GetParameters(expectedUri), GetParameters(request.RequestUri));
        }

        public static HttpResponseMessage Json(String json)
        {
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            };
        }

        private static String[] GetParameters(Uri uri)
        {
            var query = uri.GetComponents(UriComponents.Query, UriFormat.UriEscaped);
            return query.Split('&').OrderBy(value => value, StringComparer.Ordinal).ToArray();
        }
    }
}
