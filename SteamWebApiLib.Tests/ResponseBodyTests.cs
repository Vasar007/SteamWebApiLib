using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using SteamWebApiLib.Exceptions;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Tests.Helpers;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;
using SteamWebApiLib.Tests.TestCases;
using Xunit;

namespace SteamWebApiLib.Tests
{
    public sealed class ResponseBodyTests
    {
        private static readonly TimeSpan Watchdog = TimeSpan.FromSeconds(10);

        public ResponseBodyTests()
        {
        }

        [Theory]
        [ClassData(typeof(TextRouteCases))]
        public async Task Requests_TextThatLooksLikeDate_ReturnItUnchanged(TestCase<TextRoute> testCase)
        {
            // Arrange.
            var route = testCase.Value;
            const String text = "2024-05-01T10:00:00+02:00";
            using (var fixture = ResponseFixture.ForContent(new StringContent(route.GetBody(text))))
            {
                // Act.
                var actual = await route.ReadTextAsync(fixture.Client);

                // Assert.
                Assert.Equal(text, actual);
            }
        }

        [Theory]
        [ClassData(typeof(TextRouteCases))]
        public async Task Requests_DeclaredUtf16_DecodeAccentedText(TestCase<TextRoute> testCase)
        {
            // Arrange.
            var route = testCase.Value;
            const String text = "Café";
            var content = new StringContent(route.GetBody(text), Encoding.Unicode, "application/json");
            using (var fixture = ResponseFixture.ForContent(content))
            {
                // Act.
                var actual = await route.ReadTextAsync(fixture.Client);

                // Assert.
                Assert.Equal(text, actual);
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_UnsupportedCharacterSet_ThrowsBadRequest()
        {
            // Arrange.
            foreach (var charset in new[] { "no-such-charset", "utf-7" })
            {
                var content = new StringContent(@"{""status"":1,""featured_win"":[]}");
                content.Headers.ContentType!.CharSet = charset;
                using (var fixture = ResponseFixture.ForContent(content))
                {
                    // Act & Assert.
                    await Assert.ThrowsAsync<SteamApiBadRequestException>(() => fixture.Client.GetFeaturedAppsAsync());
                }
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_HandlerOpenedTheBody_ReadsItFromTheStart()
        {
            // Arrange.
            var content = new StreamContent(new MemoryStream(Encoding.UTF8.GetBytes(SteamResponses.FeaturedApps)));
            await content.ReadAsStreamAsync();
            using (var fixture = ResponseFixture.ForContent(content))
            {
                // Act.
                var apps = await fixture.Client.GetFeaturedAppsAsync();

                // Assert.
                Assert.Equal(SteamResponses.FirstWindowsAppId, apps.FeaturedWin?[0]?.Id);
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_HandlerReadTheStartOfABufferedBody_ReadsAllOfIt()
        {
            // Arrange.
            var content = new StreamContent(new MemoryStream(Encoding.UTF8.GetBytes(SteamResponses.FeaturedApps)));
            await content.LoadIntoBufferAsync();
            var start = await content.ReadAsStreamAsync();
            start.ReadByte();
            using (var fixture = ResponseFixture.ForContent(content))
            {
                // Act.
                var apps = await fixture.Client.GetFeaturedAppsAsync();

                // Assert.
                Assert.Equal(SteamResponses.FirstWindowsAppId, apps.FeaturedWin?[0]?.Id);
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_HandlerReadAndClosedTheBody_ReadsItAgain()
        {
            // Arrange.
            var content = new StringContent(SteamResponses.FeaturedApps);
            using (var log = new StreamReader(await content.ReadAsStreamAsync()))
            {
                await log.ReadToEndAsync();
            }
            using (var fixture = ResponseFixture.ForContent(content))
            {
                // Act.
                var apps = await fixture.Client.GetFeaturedAppsAsync();

                // Assert.
                Assert.Equal(SteamResponses.FirstWindowsAppId, apps.FeaturedWin?[0]?.Id);
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_HandlerFailedToReadTheBody_ReadsItAgain()
        {
            // Arrange.
            var attempts = 0;
            async IAsyncEnumerable<Object> ReadApps()
            {
                await Task.CompletedTask;
                if (++attempts == 1) throw new IOException("The first read failed.");
                yield return new { id = SteamResponses.FirstWindowsAppId };
            }
            var content = JsonContent.Create(new { status = 1, featured_win = ReadApps() });
            await Assert.ThrowsAsync<HttpRequestException>(() => content.ReadAsStreamAsync());
            using (var fixture = ResponseFixture.ForContent(content))
            {
                // Act.
                var apps = await fixture.Client.GetFeaturedAppsAsync();

                // Assert.
                Assert.Equal(SteamResponses.FirstWindowsAppId, apps.FeaturedWin?[0]?.Id);
            }
        }

        [Theory]
        [ClassData(typeof(TextRouteCases))]
        public async Task Requests_BodyWithoutObject_ThrowBadRequest(TestCase<TextRoute> testCase)
        {
            // Arrange.
            var route = testCase.Value;
            foreach (var body in new[] { "null", "[]", "" })
            {
                using (var fixture = ResponseFixture.ForContent(new StringContent(body)))
                {
                    // Act & Assert.
                    await Assert.ThrowsAsync<SteamApiBadRequestException>(
                        () => route.ReadTextAsync(fixture.Client)
                    );
                }
            }
        }

        [Theory]
        [ClassData(typeof(TextRouteCases))]
        public async Task Requests_ContentAfterResponse_ThrowReaderException(TestCase<TextRoute> testCase)
        {
            // Arrange.
            var route = testCase.Value;
            var body = route.GetBody("Game") + "{}";
            using (var fixture = ResponseFixture.ForContent(new StringContent(body)))
            {
                // Act & Assert.
                await Assert.ThrowsAsync<JsonReaderException>(() => route.ReadTextAsync(fixture.Client));
            }
        }

        [Theory]
        [ClassData(typeof(TextRouteCases))]
        public async Task Requests_LateHeaders_ContinueOutsideTheUiContext(TestCase<TextRoute> testCase)
        {
            // Arrange.
            var route = testCase.Value;
            const String text = "Game";
            var context = new UiContext();
            var headers = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using (var fixture = ResponseFixture.ForLateHeaders(route.GetBody(text), headers.Task))
            {
                // Act.
                var pending = context.Start(() => route.ReadTextAsync(fixture.Client));
                headers.SetResult();
                var actual = await pending;

                // Assert.
                Assert.Equal(text, actual);
                Assert.Equal(0, context.CallbackCount);
            }
        }

        [Fact]
        public async Task GetAppListAsync_LateHeaders_ContinueOutsideTheUiContext()
        {
            // Arrange.
            var context = new UiContext();
            var headers = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using (var fixture = SteamClientFixture.ForCatalog(
                CatalogFixture.CatalogUrl,
                SteamResponses.AppList,
                CatalogFixture.TestKey,
                headers.Task
            ))
            {
                // Act.
                var pending = context.Start(() => fixture.Client.GetAppListAsync());
                headers.SetResult();
                await pending;

                // Assert.
                Assert.Equal(0, context.CallbackCount);
            }
        }

        [Theory]
        [ClassData(typeof(TextRouteCases))]
        public async Task Requests_LateBody_ContinueOutsideTheUiContext(TestCase<TextRoute> testCase)
        {
            // Arrange.
            var route = testCase.Value;
            const String text = "Game";
            var context = new UiContext();
            var content = new PendingContent(route.GetBody(text));
            using (var fixture = ResponseFixture.ForContent(content))
            {
                // Act.
                var pending = context.Start(() => route.ReadTextAsync(fixture.Client));
                content.Release();
                var actual = await pending;

                // Assert.
                Assert.Equal(text, actual);
                Assert.Equal(0, context.CallbackCount);
            }
        }

        [Theory]
        [ClassData(typeof(TextRouteCases))]
        public async Task Requests_BrokenErrorBody_RetryAndReturnTheNextResponse(TestCase<TextRoute> testCase)
        {
            // Arrange.
            var route = testCase.Value;
            const String text = "Game";
            using (var fixture = ResponseFixture.ForReplies(BrokenError(), Success(route, text)))
            {
                // Act.
                var actual = await route.ReadTextAsync(fixture.Client);

                // Assert.
                Assert.Equal(text, actual);
                Assert.Equal(2, fixture.CallCount);
            }
        }

        [Theory]
        [ClassData(typeof(TextRouteCases))]
        public async Task Requests_BrokenErrorBodyAfterLastRetry_ReportStatus(TestCase<TextRoute> testCase)
        {
            // Arrange.
            var route = testCase.Value;
            using (var fixture = ResponseFixture.ForReplies(BrokenError(), BrokenError()))
            {
                // Act & Assert.
                var error = await Assert.ThrowsAsync<HttpRequestException>(
                    () => route.ReadTextAsync(fixture.Client)
                );
                Assert.Equal(HttpStatusCode.ServiceUnavailable, error.StatusCode);
                Assert.Equal(2, fixture.CallCount);
            }
        }

        [Theory]
        [ClassData(typeof(TextRouteCases))]
        public async Task Requests_BrokenSuccessfulBody_FailWithoutRetry(TestCase<TextRoute> testCase)
        {
            // Arrange.
            var route = testCase.Value;
            var broken = new HttpResponseMessage { Content = new BrokenContent() };
            using (var fixture = ResponseFixture.ForReplies(broken, Success(route, "Game")))
            {
                // Act & Assert.
                await Assert.ThrowsAsync<HttpRequestException>(() => route.ReadTextAsync(fixture.Client));
                Assert.Equal(1, fixture.CallCount);
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_CanceledDuringBody_ReportsTheCallerToken()
        {
            // Arrange.
            using (var caller = new CancellationTokenSource())
            using (var fixture = ResponseFixture.ForContent(new PendingContent("{}")))
            {
                var pending = fixture.Client.GetFeaturedAppsAsync(caller.Token);

                // Act.
                caller.Cancel();

                // Assert.
                var error = await Assert.ThrowsAsync<TaskCanceledException>(() => pending.WaitAsync(Watchdog));
                Assert.Equal(caller.Token, error.CancellationToken);
                Assert.IsType<IOException>(error.GetBaseException());
            }
        }

        [Fact]
        public async Task GetFeaturedAppsAsync_DisposedDuringBody_CancelsTheRead()
        {
            // Arrange.
            using (var fixture = ResponseFixture.ForContent(new PendingContent("{}")))
            {
                var pending = fixture.Client.GetFeaturedAppsAsync();

                // Act.
                fixture.Client.Dispose();

                // Assert.
                var error = await Assert.ThrowsAsync<TaskCanceledException>(() => pending.WaitAsync(Watchdog));
                Assert.True(error.CancellationToken.IsCancellationRequested);
                Assert.IsType<IOException>(error.GetBaseException());
            }
        }

        [Fact]
        public async Task GetReviewsAsync_RepeatedList_KeepsTheLastOne()
        {
            // Arrange.
            const String body = @"{""response"":{""reviews"":[{""review"":""First""}],""reviews"":[{""review"":""Second""}]}}";
            using (var fixture = ResponseFixture.ForContent(new StringContent(body)))
            {
                // Act.
                var page = await fixture.Client.GetReviewsAsync(new GetReviewsRequest(42));

                // Assert.
                Assert.NotNull(page.Reviews);
                Assert.Equal("Second", Assert.Single(page.Reviews).Comment);
            }
        }

        private static HttpResponseMessage BrokenError()
        {
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) { Content = new BrokenContent() };
        }

        private static HttpResponseMessage Success(TextRoute route, String text)
        {
            return StubHttpMessageHandler.Json(route.GetBody(text));
        }
    }
}
