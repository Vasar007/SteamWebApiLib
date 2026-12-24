using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using SteamWebApiLib.Exceptions;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLibTests.Helpers.Stubs.Http;
using SteamWebApiLibTests.TestCases;
using Xunit;

namespace SteamWebApiLibTests
{
    public sealed class ResponseBodyTests
    {
        public ResponseBodyTests()
        {
        }

        [Theory]
        [ClassData(typeof(TextRouteCases))]
        public async Task Requests_TextThatLooksLikeDate_ReturnItUnchanged(String route)
        {
            // Arrange.
            const String text = "2024-05-01T10:00:00+02:00";
            using (var fixture = ResponseFixture.ForContent(new StringContent(TextRouteCases.GetBody(route, text))))
            {
                // Act.
                var actual = await TextRouteCases.ReadTextAsync(route, fixture.Client);

                // Assert.
                Assert.Equal(text, actual);
            }
        }

        [Theory]
        [ClassData(typeof(TextRouteCases))]
        public async Task Requests_DeclaredUtf16_DecodeAccentedText(String route)
        {
            // Arrange.
            const String text = "Café";
            var content = new StringContent(TextRouteCases.GetBody(route, text), Encoding.Unicode, "application/json");
            using (var fixture = ResponseFixture.ForContent(content))
            {
                // Act.
                var actual = await TextRouteCases.ReadTextAsync(route, fixture.Client);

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
        public async Task Requests_BodyWithoutObject_ThrowBadRequest(String route)
        {
            // Arrange.
            foreach (var body in new[] { "null", "[]", "" })
            {
                using (var fixture = ResponseFixture.ForContent(new StringContent(body)))
                {
                    // Act & Assert.
                    await Assert.ThrowsAsync<SteamApiBadRequestException>(
                        () => TextRouteCases.ReadTextAsync(route, fixture.Client)
                    );
                }
            }
        }

        [Theory]
        [ClassData(typeof(TextRouteCases))]
        public async Task Requests_ContentAfterResponse_ThrowReaderException(String route)
        {
            // Arrange.
            var body = TextRouteCases.GetBody(route, "Game") + "{}";
            using (var fixture = ResponseFixture.ForContent(new StringContent(body)))
            {
                // Act & Assert.
                await Assert.ThrowsAsync<JsonReaderException>(() => TextRouteCases.ReadTextAsync(route, fixture.Client));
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
    }
}
