using System;
using System.Threading.Tasks;
using Newtonsoft.Json;
using SteamWebApiLib;
using SteamWebApiLibTests.Helpers.Stubs.Http;
using Xunit;

namespace SteamWebApiLibTests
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
            var body = SteamResponses.WithId(json, id).Replace("$name", name);
            var handler = new StubHttpMessageHandler(request => StubHttpMessageHandler.Json(body));
            var trailing = new StubHttpMessageHandler(
                $"https://store.steampowered.com/api/appdetails?appids={id}",
                body + "{}"
            );
            var previous = JsonConvert.DefaultSettings;
            try
            {
                JsonConvert.DefaultSettings = () => new JsonSerializerSettings { CheckAdditionalContent = true };
                using (var client = new SteamApiClient(null, handler))
                using (var trailingClient = new SteamApiClient(null, trailing))
                {
                    // Act.
                    var app = await client.GetSteamAppAsync(id);
                    var package = await client.GetPackageInfoAsync(id);

                    // Assert.
                    Assert.Equal(id, app.SteamAppId);
                    Assert.Equal(name, package.Name);
                    Assert.Equal(2, handler.CallCount);

                    // Act & Assert.
                    await Assert.ThrowsAsync<JsonReaderException>(() => trailingClient.GetSteamAppAsync(id));
                    Assert.Equal(1, trailing.CallCount);
                }
            }
            finally
            {
                JsonConvert.DefaultSettings = previous;
            }
        }

        #endregion
    }
}
