using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;
using Xunit;

namespace SteamWebApiLib.Tests
{
    public sealed class ClientRetryTests
    {
        private static readonly TimeSpan CancellationTimeout = TimeSpan.FromSeconds(5);

        public ClientRetryTests()
        {
        }

        #region GetFeaturedAppsAsync Tests

        [Fact]
        public async Task GetFeaturedAppsAsync_ServerErrors_StopAtRetryLimitAndDisposeAllResponses()
        {
            // Arrange.
            var errors = new[]
            {
                HttpStatusCode.InternalServerError,
                HttpStatusCode.ServiceUnavailable,
                HttpStatusCode.BadGateway,
                HttpStatusCode.GatewayTimeout,
            };
            using (var fixture = RetryFixture.WithResponses(errors, retryAttempts: 3))
            {
                // Act & Assert.
                await Assert.ThrowsAsync<HttpRequestException>(() => fixture.Client.GetFeaturedAppsAsync());
                Assert.Equal(4, fixture.CallCount);
                AssertResponsesDisposed(fixture);
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_SuccessfulRetry_ReturnsAppsAndDisposesBothResponses()
        {
            // Arrange.
            var replies = new[] { HttpStatusCode.InternalServerError, HttpStatusCode.OK };
            using (var fixture = RetryFixture.WithResponses(replies))
            {
                // Act.
                var result = await fixture.Client.GetFeaturedAppsAsync();

                // Assert.
                Assert.Equal(2, fixture.CallCount);
                Assert.NotNull(result.FeaturedWin);
                Assert.NotEmpty(result.FeaturedWin);
                Assert.Equal(SteamResponses.FirstWindowsAppId, result.FeaturedWin[0]?.Id);
                AssertResponsesDisposed(fixture);
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_BadRequest_ThrowsWithoutRetry()
        {
            // Arrange.
            var replies = new[] { HttpStatusCode.BadRequest };
            using (var fixture = RetryFixture.WithResponses(replies, retryAttempts: 3))
            {
                // Act & Assert.
                await Assert.ThrowsAsync<HttpRequestException>(() => fixture.Client.GetFeaturedAppsAsync());
                Assert.Equal(1, fixture.CallCount);
                AssertResponsesDisposed(fixture);
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_TransportFailure_PropagatesOriginalExceptionWithoutRetry()
        {
            // Arrange.
            var failure = new HttpRequestException("Connection lost");
            using (var fixture = RetryFixture.WithTransportFailure(failure, retryAttempts: 3))
            {
                // Act & Assert.
                var error = await Assert.ThrowsAsync<HttpRequestException>(() => fixture.Client.GetFeaturedAppsAsync());
                Assert.Same(failure, error);
                Assert.Equal(1, fixture.CallCount);
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_CallerCancels_CancelsActiveRequest()
        {
            // Arrange.
            using (var fixture = RetryFixture.CancelDuringRequest())
            {
                // Act.
                var pending = fixture.Client.GetFeaturedAppsAsync(fixture.Caller.Token);

                // Assert.
                Assert.True(await RetryFixture.CompletesWithinAsync(pending, CancellationTimeout));
                Assert.True(fixture.ActiveRequestCanceled);
                var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
                Assert.Equal(fixture.Caller.Token, error.CancellationToken);
                Assert.Equal(1, fixture.CallCount);
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_CallerCancelsDuringBackoff_StopsBeforeNextAttempt()
        {
            // Arrange.
            var replies = new[] { HttpStatusCode.ServiceUnavailable };
            using (var fixture = RetryFixture.WithResponses(replies, backoffSeconds: 30))
            {
                var pending = fixture.Client.GetFeaturedAppsAsync(fixture.Caller.Token);
                Assert.Equal(1, fixture.CallCount);
                Assert.False(pending.IsCompleted);
                AssertResponsesDisposed(fixture);

                // Act.
                fixture.Caller.Cancel();

                // Assert.
                Assert.True(await RetryFixture.CompletesWithinAsync(pending, CancellationTimeout));
                var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
                Assert.Equal(fixture.Caller.Token, error.CancellationToken);
                Assert.Equal(1, fixture.CallCount);
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_DisposedDuringBackoff_CancelsTheDelay()
        {
            // Arrange.
            var replies = new[] { HttpStatusCode.ServiceUnavailable };
            using (var fixture = RetryFixture.WithResponses(replies, backoffSeconds: 30))
            {
                var pending = fixture.Client.GetFeaturedAppsAsync(fixture.Caller.Token);
                Assert.False(pending.IsCompleted);

                // Act.
                fixture.Client.Dispose();

                // Assert.
                Assert.True(await RetryFixture.CompletesWithinAsync(pending, CancellationTimeout));
                var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
                Assert.True(error.CancellationToken.IsCancellationRequested);
                Assert.Equal(1, fixture.CallCount);
            }
        }

        #endregion

        #region Helper Methods

        private static void AssertResponsesDisposed(RetryFixture fixture)
        {
            Assert.Equal(fixture.CallCount, fixture.Responses.Count);
            Assert.All(
                fixture.Responses,
                response =>
                {
                    var status = response.StatusCode;
                    Assert.Throws<ObjectDisposedException>(() =>
                    {
                        response.StatusCode = status;
                    });
                }
            );
        }

        #endregion
    }
}
