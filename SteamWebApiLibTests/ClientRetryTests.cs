using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using SteamWebApiLib;
using SteamWebApiLibTests.Helpers.Stubs.Http;
using Xunit;

namespace SteamWebApiLibTests
{
    public sealed class ClientRetryTests
    {
        public ClientRetryTests()
        {
        }

        #region GetFeaturedAppsAsync Tests

        [Fact]
        public async Task GetFeaturedAppsAsync_StopsAtConfiguredLimitAndDisposesDiscardedResponses()
        {
            // Arrange.
            using (var first = new HttpResponseMessage(HttpStatusCode.InternalServerError))
            using (var second = new HttpResponseMessage(HttpStatusCode.ServiceUnavailable))
            using (var third = new HttpResponseMessage(HttpStatusCode.BadGateway))
            using (var last = new HttpResponseMessage(HttpStatusCode.GatewayTimeout))
            {
                var replies = new Queue<HttpResponseMessage>(new[] { first, second, third, last });
                var handler = new StubHttpMessageHandler(request => replies.Dequeue());
                using (var client = CreateClient(handler))
                {
                    // Act.
                    await Assert.ThrowsAsync<HttpRequestException>(() => client.GetFeaturedAppsAsync());

                    // Assert.
                    Assert.Equal(4, handler.CallCount);
                    AssertDisposed(first);
                    AssertDisposed(second);
                    AssertDisposed(third);
                    AssertDisposed(last);
                }
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_ReturnsTheSuccessfulRetryAndDisposesBothResponses()
        {
            // Arrange.
            using (var first = new HttpResponseMessage(HttpStatusCode.InternalServerError))
            using (var second = StubHttpMessageHandler.Json(SteamResponses.FeaturedApps))
            {
                var replies = new Queue<HttpResponseMessage>(new[] { first, second });
                var handler = new StubHttpMessageHandler(request => replies.Dequeue());
                using (var client = CreateClient(handler))
                {
                    // Act.
                    var result = await client.GetFeaturedAppsAsync();

                    // Assert.
                    Assert.Equal(2, handler.CallCount);
                    Assert.Equal(300, result.FeaturedWin[0].Id);
                    AssertDisposed(first);
                    AssertDisposed(second);
                }
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_DoesNotRetryClientErrors()
        {
            // Arrange.
            var handler = new StubHttpMessageHandler(request => new HttpResponseMessage(HttpStatusCode.BadRequest));
            using (var client = CreateClient(handler))
            {
                // Act.
                await Assert.ThrowsAsync<HttpRequestException>(() => client.GetFeaturedAppsAsync());

                // Assert.
                Assert.Equal(1, handler.CallCount);
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_PropagatesTransportFailureWithoutRetry()
        {
            // Arrange.
            var failure = new HttpRequestException("Connection lost");
            var handler = new StubHttpMessageHandler(request => throw failure);
            using (var client = CreateClient(handler))
            {
                // Act.
                var error = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetFeaturedAppsAsync());

                // Assert.
                Assert.Same(failure, error);
                Assert.Equal(1, handler.CallCount);
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_CancellationReachesTheActiveRequest()
        {
            using (var source = new CancellationTokenSource())
            {
                var handler = new StubHttpMessageHandler((request, token) =>
                {
                    source.Cancel();
                    Assert.True(token.IsCancellationRequested);
                    token.ThrowIfCancellationRequested();
                    return StubHttpMessageHandler.Json(SteamResponses.FeaturedApps);
                });
                using (var client = CreateClient(handler))
                {
                    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetFeaturedAppsAsync(source.Token));
                    Assert.Equal(1, handler.CallCount);
                }
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_CancellationInterruptsRetryDelay()
        {
            // Arrange.
            using (var source = new CancellationTokenSource())
            using (var timeout = new CancellationTokenSource())
            using (var reply = new HttpResponseMessage(HttpStatusCode.ServiceUnavailable))
            {
                var handler = new StubHttpMessageHandler(request => reply);
                using (var client = CreateClient(handler, backoff: 30))
                {
                    // The handler completes synchronously. Only the retry delay remains.
                    var pending = client.GetFeaturedAppsAsync(source.Token);
                    Assert.Equal(1, handler.CallCount);
                    Assert.False(pending.IsCompleted);

                    // Act.
                    source.Cancel();

                    // Assert.
                    var limit = Task.Delay(TimeSpan.FromSeconds(5), timeout.Token);
                    var completed = await Task.WhenAny(pending, limit);
                    timeout.Cancel();
                    Assert.Same(pending, completed);
                    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
                    Assert.Equal(1, handler.CallCount);
                    AssertDisposed(reply);
                }
            }
        }

        #endregion

        #region Helper Methods

        private static SteamApiClient CreateClient(StubHttpMessageHandler handler, Int32 backoff = 0)
        {
            var config = new SteamApiConfig { RetryAttempts = 3, RetryBackoffExponent = backoff };
            return new SteamApiClient(config, handler);
        }

        private static void AssertDisposed(HttpResponseMessage reply)
        {
            Assert.Throws<ObjectDisposedException>(() =>
            {
                reply.StatusCode = HttpStatusCode.OK;
            });
        }

        #endregion
    }
}
