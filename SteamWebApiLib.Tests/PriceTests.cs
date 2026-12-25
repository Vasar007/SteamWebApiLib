using System;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SteamWebApiLib.Models.AppDetails;
using SteamWebApiLib.Models.Common;
using SteamWebApiLib.Models.Featured;
using SteamWebApiLib.Tests.Helpers;
using SteamWebApiLib.Tests.Helpers.Generators.Prices;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;
using SteamWebApiLib.Tests.TestCases;
using Xunit;

namespace SteamWebApiLib.Tests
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
        public async Task GetSteamAppAsync_IntegerCents_UsesTheSameScaleAcrossCultures(TestCase<String> testCase)
        {
            // Arrange.
            var culture = testCase.Value;
            const Int32 appId = 42;
            var url = $"{SteamClientFixture.StoreUrl}/api/appdetails?appids={appId}";
            var body = PriceSamples.AppResponse(appId, InitialCents, FinalCents, individualCents: 9);
            using (new CultureScope(culture))
            using (var fixture = SteamClientFixture.ForResponse(url, body))
            {
                // Act.
                var app = await fixture.Client.GetSteamAppAsync(appId);

                // Assert.
                Assert.Equal(1, fixture.CallCount);
                Assert.NotNull(app.PriceOverview);
                Assert.Equal(InitialPrice, app.PriceOverview.Initial);
                Assert.Equal(FinalPrice, app.PriceOverview.Final);
                Assert.Equal(0.09, app.PriceOverview.Individual);
            }
        }

        [Fact]
        public void GetHashCode_PricesWithoutDiscount_SpreadOverManyValues()
        {
            // Arrange.
            const Int32 count = 100;
            var prices = Enumerable.Range(1, count).Select(price => new PriceOverview { Currency = "USD", Initial = price, Final = price });

            // Act.
            var hashes = prices.Select(price => price.GetHashCode()).Distinct();

            // Assert.
            Assert.InRange(hashes.Count(), count / 2, count);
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
            var items = FeaturedApps.FromJson(json)?.FeaturedWin;

            // Assert.
            Assert.NotNull(items);
            Assert.Equal(4, items.Length);
            Assert.All(items, item => Assert.NotNull(item));
            Assert.Equal(1.0, items[0]?.OriginalPrice);
            Assert.Equal(0.0, items[0]?.FinalPrice);
            Assert.Equal(0.99, items[1]?.OriginalPrice);
            Assert.Equal(0.01, items[1]?.FinalPrice);
            Assert.Equal(0.10, items[2]?.OriginalPrice);
            Assert.Null(items[2]?.FinalPrice);
            Assert.Null(items[3]?.FinalPrice);
        }

        [Theory]
        [ClassData(typeof(InvalidPriceBlockCases))]
        public void FromJson_InvalidPriceBlock_ThrowsInsteadOfReturningZero(TestCase<String> testCase)
        {
            // Arrange.
            var price = testCase.Value;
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
            Assert.NotNull(price);
            Assert.Equal(InitialPrice, price.Initial);
            Assert.Equal(FinalPrice, price.Final);
        }

        [Fact]
        public void SerializeObject_IgnoreDefaults_PreservesAnExplicitZeroPrice()
        {
            // Arrange.
            const Int32 freePrice = 0;
            var app = SteamApp.FromJson(PriceSamples.AppJson(InitialCents, freePrice));
            var settings = PriceSamples.SerializationSettings(DefaultValueHandling.Ignore);

            // Act.
            var saved = JsonConvert.SerializeObject(app, settings);

            // Assert.
            var restored = SteamApp.FromJson(saved);
            Assert.NotNull(restored);
            Assert.NotNull(restored.PriceOverview);
            Assert.Equal(freePrice, restored.PriceOverview.Final);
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
                var final = saved["final"];
                Assert.NotNull(final);
                Assert.Equal(cents, (Int32)final);
            }
        }

        [Theory]
        [ClassData(typeof(InvalidPriceAmountCases))]
        public void SerializeObject_InvalidAmount_ThrowsInsteadOfRounding(TestCase<Double> testCase)
        {
            // Arrange.
            var price = new PriceOverview { Final = testCase.Value };

            // Act & Assert.
            Assert.Throws<JsonSerializationException>(() => JsonConvert.SerializeObject(price));
        }

        [Fact]
        public void SerializeObject_AppWithDiscount_WritesIntegerCentsAndRestoresPrices()
        {
            // Arrange.
            var app = SteamApp.FromJson(PriceSamples.AppJson(InitialCents, FinalCents));

            // Act.
            var saved = JsonConvert.SerializeObject(app);
            var restored = SteamApp.FromJson(saved);

            // Assert.
            var price = JObject.Parse(saved)["price_overview"];
            Assert.NotNull(price);
            var initial = price["initial"];
            var final = price["final"];
            Assert.NotNull(initial);
            Assert.NotNull(final);
            Assert.Equal(JTokenType.Integer, initial.Type);
            Assert.Equal(InitialCents, (Int32)initial);
            Assert.Equal(JTokenType.Integer, final.Type);
            Assert.Equal(FinalCents, (Int32)final);

            Assert.NotNull(restored);
            Assert.NotNull(restored.PriceOverview);
            Assert.Equal(InitialPrice, restored.PriceOverview.Initial);
            Assert.Equal(FinalPrice, restored.PriceOverview.Final);
        }
    }
}
