using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace SteamWebApiLibTests.Helpers.Stubs.Http
{
    internal sealed class HandlerProbe : DelegatingHandler
    {
        public Boolean IsDisposed { get; private set; }

        public HandlerProbe(HttpMessageHandler inner)
            : base(inner)
        {
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            throw new InvalidOperationException("The client sent a request before validating its handlers.");
        }

        protected override void Dispose(Boolean disposing)
        {
            IsDisposed = true;
            base.Dispose(disposing);
        }
    }
}
