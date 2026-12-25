using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace SteamWebApiLib.Tests.Helpers.Stubs.Http
{
    internal sealed class HandlerProbe : DelegatingHandler
    {
        public Boolean IsDisposed { get; private set; }
        public Boolean ThrowOnDispose { get; init; }
        public Func<HttpResponseMessage>? Respond { get; init; }
        public Int32 CallCount { get; private set; }

        public HandlerProbe()
        {
        }

        public HandlerProbe(HttpMessageHandler inner)
            : base(inner)
        {
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            CallCount++;
            if (Respond == null)
            {
                throw new InvalidOperationException("The client sent a request before validating its handlers.");
            }

            return Task.FromResult(Respond());
        }

        protected override void Dispose(Boolean disposing)
        {
            IsDisposed = true;
            base.Dispose(disposing);
            if (disposing && ThrowOnDispose) throw new InvalidOperationException("Handler disposal failed.");
        }
    }
}
