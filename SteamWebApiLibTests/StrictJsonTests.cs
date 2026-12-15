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
    }

    [Collection(nameof(StrictJsonTests))]
    public sealed class StrictJsonTests
    {
        public StrictJsonTests()
        {
        }

        [Fact]
        public async Task ExtraContentCheckAppliesToTheWholeResponse()
        {
            const Int32 id = 42;
            const String json = @"{""$id"":{""data"":{""steam_appid"":$id,""name"":""Right""},""success"":true}}";
            var body = SteamResponses.WithId(json, id);
            var handler = new StubHttpMessageHandler(request => StubHttpMessageHandler.Json(body));
            var previous = JsonConvert.DefaultSettings;
            try
            {
                JsonConvert.DefaultSettings = () => new JsonSerializerSettings { CheckAdditionalContent = true };
                using (var client = new SteamApiClient(null, handler))
                {
                    var app = await client.GetSteamAppAsync(id);
                    var package = await client.GetPackageInfoAsync(id);

                    Assert.Equal(id, app.SteamAppId);
                    Assert.Equal("Right", package.Name);
                    Assert.Equal(2, handler.CallCount);
                }

                var trailing = new StubHttpMessageHandler(request => StubHttpMessageHandler.Json(body + "{}"));
                using (var client = new SteamApiClient(null, trailing))
                {
                    await Assert.ThrowsAsync<JsonReaderException>(() => client.GetSteamAppAsync(id));
                }
            }
            finally
            {
                JsonConvert.DefaultSettings = previous;
            }
        }
    }
}
