using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using SteamWebApiLib;

namespace SteamWebApiLibTests.Helpers.Stubs.Http
{
    internal sealed class RetryFixture : IDisposable
    {
        private const Int32 DefaultRetryAttempts = 3;
        private const Int32 NoDelay = 0;

        private readonly List<HttpResponseMessage> _responses = new List<HttpResponseMessage>();
        private readonly StubHttpMessageHandler _handler;

        public SteamApiClient Client { get; }
        public CancellationTokenSource Caller { get; } = new CancellationTokenSource();
        public Boolean ActiveRequestCanceled { get; private set; }
        public Int32 CallCount => _handler.CallCount;
        public IReadOnlyList<HttpResponseMessage> Responses => _responses;

        private RetryFixture(
            Func<RetryFixture, CancellationToken, HttpResponseMessage> respond,
            Int32 retryAttempts = DefaultRetryAttempts,
            Int32 backoffSeconds = NoDelay
        )
        {
            try
            {
                var config = new SteamApiConfig
                {
                    RetryAttempts = retryAttempts,
                    RetryBackoffExponent = backoffSeconds,
                };
                _handler = new StubHttpMessageHandler((request, token) => respond(this, token));
                Client = new SteamApiClient(config, _handler);
            }
            catch
            {
                _handler?.Dispose();
                Caller.Dispose();
                throw;
            }
        }

        public static RetryFixture WithResponses(
            HttpStatusCode[] statuses,
            Int32 retryAttempts = DefaultRetryAttempts,
            Int32 backoffSeconds = NoDelay
        )
        {
            var pending = new Queue<HttpStatusCode>(statuses);
            return new RetryFixture(
                (fixture, token) => fixture.Reply(pending.Dequeue()),
                retryAttempts,
                backoffSeconds
            );
        }

        public static RetryFixture WithTransportFailure(HttpRequestException failure, Int32 retryAttempts)
        {
            return new RetryFixture((fixture, token) => throw failure, retryAttempts);
        }

        public static RetryFixture CancelDuringRequest()
        {
            return new RetryFixture((fixture, token) =>
            {
                fixture.Caller.Cancel();
                fixture.ActiveRequestCanceled = token.IsCancellationRequested;
                token.ThrowIfCancellationRequested();
                return fixture.Reply(HttpStatusCode.OK);
            });
        }

        public static async Task<Boolean> CompletesWithinAsync(Task pending, TimeSpan timeout)
        {
            using (var timer = new CancellationTokenSource())
            {
                var limit = Task.Delay(timeout, timer.Token);
                var completed = await Task.WhenAny(pending, limit);
                timer.Cancel();
                return completed == pending;
            }
        }

        public void Dispose()
        {
            // A failed assertion can leave a retry delay in progress.
            try
            {
                Caller.Cancel();
            }
            finally
            {
                Client.Dispose();
                Caller.Dispose();
            }
        }

        private HttpResponseMessage Reply(HttpStatusCode status)
        {
            // The client owns each response. Keep references only to observe disposal.
            var response = status == HttpStatusCode.OK
                ? StubHttpMessageHandler.Json(SteamResponses.FeaturedApps)
                : new HttpResponseMessage(status);
            _responses.Add(response);
            return response;
        }
    }
}
