using System.Net;
using System.Threading.Tasks;
using SteamWebApiLibTests.Helpers.Stubs.Http;
using Xunit;

namespace SteamWebApiLibTests
{
    public sealed class CatalogRedirectTests
    {
        public CatalogRedirectTests()
        {
        }

        [Fact]
        public async Task CreateCatalogHandler_ReturnsTheRedirectWithoutRequestingItsTarget()
        {
            // Arrange.
            await using var fixture = new CatalogRedirectFixture();

            // Act.
            using var response = await fixture.Client.GetAsync(fixture.CatalogUrl, fixture.Token);

            // Assert.
            Assert.Equal(1, fixture.RequestCount);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal("/other", response.Headers.Location?.OriginalString);
            Assert.False(fixture.Handler.UseCookies);
        }
    }
}
