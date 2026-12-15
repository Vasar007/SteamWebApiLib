using System;
using System.Globalization;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SteamWebApiLib;
using SteamWebApiLib.Models.AppDetails;
using SteamWebApiLib.Models.Common;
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
        public void InvalidPriceBlockCannotBecomeAFreeGame(String price)
        {
            var json = @"{""price_overview"":" + price + "}";

            Assert.Throws<JsonSerializationException>(() => SteamApp.FromJson(json));
        }

        [Fact]
        public void InMemoryIntegerAmountsUseTheSameScaleAsJsonText()
        {
            var json = JObject.FromObject(new { initial = 1900, final = 1425U });

            var price = json.ToObject<PriceOverview>();

            Assert.Equal(19, price.Initial);
            Assert.Equal(14.25, price.Final);
        }

        [Fact]
        public void SavingWithoutDefaultsPreservesAnExplicitZeroPrice()
        {
            const String json = @"{""price_overview"":{""initial"":1900,""final"":0}}";
            var app = SteamApp.FromJson(json);
            var settings = new JsonSerializerSettings { DefaultValueHandling = DefaultValueHandling.Ignore };

            var saved = JsonConvert.SerializeObject(app, settings);

            Assert.Equal(0, SteamApp.FromJson(saved).PriceOverview.Final);
        }

        [Fact]
        public void SavingEachCentBelowOneHundredUnitsPreservesTheAmount()
        {
            for (var cents = 0; cents < 10000; cents++)
            {
                var price = new PriceOverview { Final = cents / 100.0 };

                var saved = JObject.FromObject(price);

                Assert.Equal(cents, (Int32)saved["final"]);
            }
        }

        [Theory]
        [MemberData(nameof(PriceCases.InvalidAmounts), MemberType = typeof(PriceCases))]
        public void SavingInvalidAmountsDoesNotRoundThemIntoPrices(Double amount)
        {
            var price = new PriceOverview { Final = amount };

            Assert.Throws<JsonSerializationException>(() => JsonConvert.SerializeObject(price));
        }

        [Fact]
        public void SavingAnAppKeepsThePriceInCents()
        {
            const String json = @"{""price_overview"":{""initial"":1900,""final"":1425}}";
            var app = SteamApp.FromJson(json);

            var saved = JsonConvert.SerializeObject(app);
            var price = JObject.Parse(saved)["price_overview"];
            var restored = SteamApp.FromJson(saved);

            Assert.Equal(JTokenType.Integer, price["initial"].Type);
            Assert.Equal(1900, (Int32)price["initial"]);
            Assert.Equal(JTokenType.Integer, price["final"].Type);
            Assert.Equal(1425, (Int32)price["final"]);

            Assert.Equal(19, restored.PriceOverview.Initial);
            Assert.Equal(14.25, restored.PriceOverview.Final);
        }
    }
}
