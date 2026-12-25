using System;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using SteamWebApiLib.Tests.Helpers;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;
using SteamWebApiLib.Tests.TestCases;
using Xunit;

namespace SteamWebApiLib.Tests
{
    [CollectionDefinition(nameof(StrictJsonTests), DisableParallelization = true)]
    public sealed class StrictJsonCollection
    {
        public StrictJsonCollection()
        {
        }
    }

    [Collection(nameof(StrictJsonTests))]
    public sealed class StrictJsonTests
    {
        public StrictJsonTests()
        {
        }

        #region ReadDetails Tests

        [Fact]
        public async Task ReadDetails_StrictJson_RejectsContentOnlyAfterWholeResponse()
        {
            // Arrange.
            const Int32 id = 42;
            const String name = "Right";
            const String json = @"{""$id"":{""data"":{""steam_appid"":$id,""name"":""$name""},""success"":true}}";
            var appUrl = $"https://store.steampowered.com/api/appdetails?appids={id}";
            var packageUrl = $"https://store.steampowered.com/api/packagedetails?packageids={id}";
            using (new StrictJsonScope())
            using (var fixture = ResponseFixture.ForAppAndPackage(appUrl, packageUrl, json, id, name))
            using (var trailing = ResponseFixture.ForJson(appUrl, json + "{}", id, name))
            {
                // Act.
                var app = await fixture.Client.GetSteamAppAsync(id);
                var package = await fixture.Client.GetPackageInfoAsync(id);

                // Assert.
                Assert.Equal(id, app.SteamAppId);
                Assert.Equal(name, app.Name);
                Assert.Equal(id, package.SteamPackageId);
                Assert.Equal(name, package.Name);
                Assert.Equal(2, fixture.CallCount);

                // Act & Assert.
                await Assert.ThrowsAsync<JsonReaderException>(() => trailing.Client.GetSteamAppAsync(id));
                Assert.Equal(1, trailing.CallCount);
            }
        }

        #endregion

        #region Host Settings Tests

        [Theory]
        [ClassData(typeof(TextRouteCases))]
        public async Task Requests_StrictJson_IgnoreNewSteamFields(TestCase<TextRoute> testCase)
        {
            // Arrange.
            var route = testCase.Value;
            const String text = "Game";
            var content = new StringContent(route.GetBody(text));
            using (new StrictJsonScope())
            using (var fixture = ResponseFixture.ForContent(content))
            {
                // Act.
                var actual = await route.ReadTextAsync(fixture.Client);

                // Assert.
                Assert.Equal(text, actual);
            }
        }

        #endregion
    }
}
