using System;
using System.Globalization;
using System.Threading.Tasks;
using Newtonsoft.Json;
using SteamWebApiLib;
using SteamWebApiLib.Models.AppDetails;
using SteamWebApiLib.Models.Featured;
using SteamWebApiLibTests.Helpers.Stubs.Http;
using Xunit;

namespace SteamWebApiLibTests
{
    public sealed class PriceTests
    {
        public PriceTests()
        {
        }

        [Theory]
        [MemberData(nameof(PriceCases.Cultures), MemberType = typeof(PriceCases))]
        public async Task StorePricesUseIntegerCents(String culture)
        {
            const String store = "https://store.invalid";
            const String body = @"{""42"":{""success"":true,""data"":{
                ""steam_appid"":42,""price_overview"":{""initial"":1900,""final"":1425,""individual"":9}
            }}}";
            var handler = new StubHttpMessageHandler(store + "/api/appdetails?appids=42", body);
            var config = new SteamApiConfig { SteamStoreBaseUrl = store };
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                using (var client = new SteamApiClient(config, handler))
                {
                    var app = await client.GetSteamAppAsync(42);

                    Assert.Equal(1, handler.CallCount);
                    Assert.Equal(19, app.PriceOverview.Initial);
                    Assert.Equal(14.25, app.PriceOverview.Final);
                    Assert.Equal(0.09, app.PriceOverview.Individual);
                }
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        [Fact]
        public void FeaturedPricesDistinguishZeroFromMissingAmounts()
        {
            const String json = @"{""featured_win"":[
                {""original_price"":""100"",""final_price"":0},
                {""original_price"":99,""final_price"":""1""},
                {""original_price"":10,""final_price"":null},{}
            ]}";

            var items = FeaturedApps.FromJson(json).FeaturedWin;

            Assert.Equal(1.0, items[0].OriginalPrice);
            Assert.Equal(0.0, items[0].FinalPrice);
            Assert.Equal(0.99, items[1].OriginalPrice);
            Assert.Equal(0.01, items[1].FinalPrice);
            Assert.Equal(0.10, items[2].OriginalPrice);
            Assert.Null(items[2].FinalPrice);
            Assert.Null(items[3].FinalPrice);
        }

        [Theory]
        [MemberData(nameof(PriceCases.InvalidPrices), MemberType = typeof(PriceCases))]
        public void InvalidFinalPriceCannotBecomeAFreeGame(String price)
        {
            var json = @"{""price_overview"":" + price + "}";

            Assert.Throws<JsonSerializationException>(() => SteamApp.FromJson(json));
        }

        [Fact]
        public void SavingAnAppKeepsThePriceInCents()
        {
            const String json = @"{""price_overview"":{""initial"":1900,""final"":1425}}";
            var app = SteamApp.FromJson(json);

            var saved = JsonConvert.SerializeObject(app);
            var restored = SteamApp.FromJson(saved);

            Assert.Equal(19, restored.PriceOverview.Initial);
            Assert.Equal(14.25, restored.PriceOverview.Final);
        }
    }
}
