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
using SteamWebApiLibTests.TestCases;
using Xunit;

namespace SteamWebApiLibTests
{
    public sealed class PriceTests
    {
        private const Int32 InitialCents = 1900;
        private const Int32 FinalCents = 1425;
        private const Double InitialPrice = 19.00;
        private const Double FinalPrice = 14.25;

        public PriceTests()
        {
        }

        [Theory]
        [ClassData(typeof(PriceCultureCases))]
        public async Task GetSteamAppAsync_IntegerCents_UsesTheSameScaleAcrossCultures(String culture)
        {
            // Arrange.
            const Int32 appId = 42;
            const String store = "https://store.invalid";
            var url = $"{store}/api/appdetails?appids={appId}";
            var body = CreateAppResponse(appId);
            var handler = new StubHttpMessageHandler(url, body);
            var config = new SteamApiConfig { SteamStoreBaseUrl = store };
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                using (var client = new SteamApiClient(config, handler))
                {
                    // Act.
                    var app = await client.GetSteamAppAsync(appId);

                    // Assert.
                    Assert.Equal(1, handler.CallCount);
                    Assert.Equal(InitialPrice, app.PriceOverview.Initial);
                    Assert.Equal(FinalPrice, app.PriceOverview.Final);
                    Assert.Equal(0.09, app.PriceOverview.Individual);
                }
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        [Fact]
        public void FromJson_FeaturedPrices_DistinguishesZeroFromMissingAmounts()
        {
            // Arrange.
            const String json = @"{""featured_win"":[
                {""original_price"":""100"",""final_price"":0},
                {""original_price"":99,""final_price"":""1""},
                {""original_price"":10,""final_price"":null},{}
            ]}";

            // Act.
            var items = FeaturedApps.FromJson(json).FeaturedWin;

            // Assert.
            Assert.Equal(1.0, items[0].OriginalPrice);
            Assert.Equal(0.0, items[0].FinalPrice);
            Assert.Equal(0.99, items[1].OriginalPrice);
            Assert.Equal(0.01, items[1].FinalPrice);
            Assert.Equal(0.10, items[2].OriginalPrice);
            Assert.Null(items[2].FinalPrice);
            Assert.Null(items[3].FinalPrice);
        }

        [Theory]
        [ClassData(typeof(InvalidPriceBlockCases))]
        public void FromJson_InvalidPriceBlock_ThrowsInsteadOfReturningZero(String price)
        {
            // Arrange.
            var json = @"{""price_overview"":" + price + "}";

            // Act & Assert.
            Assert.Throws<JsonSerializationException>(() => SteamApp.FromJson(json));
        }

        [Fact]
        public void ToObject_SignedAndUnsignedCents_UsesTheSameScaleAsJsonText()
        {
            // Arrange.
            var json = JObject.FromObject(new { initial = InitialCents, final = (UInt32)FinalCents });

            // Act.
            var price = json.ToObject<PriceOverview>();

            // Assert.
            Assert.Equal(InitialPrice, price.Initial);
            Assert.Equal(FinalPrice, price.Final);
        }

        [Fact]
        public void SerializeObject_IgnoreDefaults_PreservesAnExplicitZeroPrice()
        {
            // Arrange.
            const Int32 freePrice = 0;
            var app = SteamApp.FromJson(CreateAppJson(freePrice));
            var settings = new JsonSerializerSettings { DefaultValueHandling = DefaultValueHandling.Ignore };

            // Act.
            var saved = JsonConvert.SerializeObject(app, settings);

            // Assert.
            Assert.Equal(freePrice, SteamApp.FromJson(saved).PriceOverview.Final);
        }

        [Fact]
        public void FromObject_EachCentBelowOneHundredUnits_PreservesTheAmount()
        {
            const Int32 centsPerUnit = 100;
            const Int32 limitInUnits = 100;
            for (var cents = 0; cents < limitInUnits * centsPerUnit; cents++)
            {
                // Arrange.
                var price = new PriceOverview { Final = (Double)cents / centsPerUnit };

                // Act.
                var saved = JObject.FromObject(price);

                // Assert.
                Assert.Equal(cents, (Int32)saved["final"]);
            }
        }

        [Theory]
        [ClassData(typeof(InvalidPriceAmountCases))]
        public void SerializeObject_InvalidAmount_ThrowsInsteadOfRounding(Double amount)
        {
            // Arrange.
            var price = new PriceOverview { Final = amount };

            // Act & Assert.
            Assert.Throws<JsonSerializationException>(() => JsonConvert.SerializeObject(price));
        }

        [Fact]
        public void SerializeObject_AppWithDiscount_WritesIntegerCentsAndRestoresPrices()
        {
            // Arrange.
            var app = SteamApp.FromJson(CreateAppJson(FinalCents));

            // Act.
            var saved = JsonConvert.SerializeObject(app);
            var restored = SteamApp.FromJson(saved);

            // Assert.
            var price = JObject.Parse(saved)["price_overview"];
            Assert.Equal(JTokenType.Integer, price["initial"].Type);
            Assert.Equal(InitialCents, (Int32)price["initial"]);
            Assert.Equal(JTokenType.Integer, price["final"].Type);
            Assert.Equal(FinalCents, (Int32)price["final"]);

            Assert.Equal(InitialPrice, restored.PriceOverview.Initial);
            Assert.Equal(FinalPrice, restored.PriceOverview.Final);
        }

        #region Helper Methods

        private static String CreateAppResponse(Int32 appId)
        {
            var data = new
            {
                steam_appid = appId,
                price_overview = new { initial = InitialCents, final = FinalCents, individual = 9 },
            };
            var response = new JObject
            {
                [appId.ToString(CultureInfo.InvariantCulture)] = JObject.FromObject(new { success = true, data }),
            };

            return response.ToString(Formatting.None);
        }

        private static String CreateAppJson(Int32 finalCents)
        {
            return JsonConvert.SerializeObject(new
            {
                price_overview = new { initial = InitialCents, final = finalCents },
            });
        }

        #endregion
    }
}
