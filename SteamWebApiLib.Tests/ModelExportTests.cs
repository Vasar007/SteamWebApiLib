using System;
using Newtonsoft.Json;
using SteamWebApiLib.Models.AppDetails;
using SteamWebApiLib.Models.Common;
using SteamWebApiLib.Models.Featured;
using Xunit;

namespace SteamWebApiLib.Tests
{
    public sealed class ModelExportTests
    {
        public ModelExportTests()
        {
        }

        [Fact]
        public void SerializeObject_FeaturedApps_RestoresControllerAndDiscountEnd()
        {
            // Arrange.
            const String body = @"{""featured_win"":[
                {""id"":1,""controller_support"":""partial"",""discount_expiration"":1700000000},
                {""id"":2,""controller_support"":""full""},{""id"":3}
            ]}";
            var original = FeaturedApps.FromJson(body);

            // Act.
            var json = JsonConvert.SerializeObject(original);
            var restored = FeaturedApps.FromJson(json);

            // Assert.
            Assert.Contains(@"""controller_support"":""partial""", json);
            Assert.Contains(@"""controller_support"":""full""", json);
            Assert.Contains(@"""discount_expiration"":1700000000", json);
            Assert.NotNull(restored?.FeaturedWin);
            Assert.Equal(ControllerSupport.Partial, restored.FeaturedWin[0]?.ControllerSupport);
            Assert.Equal(new DateTime(2023, 11, 14, 22, 13, 20, DateTimeKind.Utc), restored.FeaturedWin[0]?.DiscountExpiration);
            Assert.Equal(ControllerSupport.Full, restored.FeaturedWin[1]?.ControllerSupport);
            Assert.Null(restored.FeaturedWin[2]?.ControllerSupport);
            Assert.Null(restored.FeaturedWin[2]?.DiscountExpiration);
        }

        [Fact]
        public void SerializeObject_SteamApp_WritesTheControllerAsText()
        {
            // Arrange.
            var original = SteamApp.FromJson(@"{""steam_appid"":1,""controller_support"":""partial""}");

            // Act.
            var json = JsonConvert.SerializeObject(original);

            // Assert.
            Assert.Contains(@"""controller_support"":""partial""", json);
            Assert.Equal(ControllerSupport.Partial, SteamApp.FromJson(json)?.ControllerSupport);
        }

        [Theory]
        [InlineData("https://video.invalid/h264.mpd?t=1&q=a%2Fb%20c")]
        [InlineData("https://video.invalid/игра/é.mpd")]
        [InlineData("not a link")]
        public void SerializeObject_MovieLink_KeepsTheTextFromSteam(String address)
        {
            // Arrange.
            var original = SteamApp.FromJson($@"{{""movies"":[{{""dash_h264"":""{address}""}}]}}");

            // Act.
            var json = JsonConvert.SerializeObject(original);
            var restored = SteamApp.FromJson(json);

            // Assert.
            Assert.Contains($@"""dash_h264"":""{address}""", json);
            Assert.NotNull(original?.Movies);
            Assert.NotNull(restored?.Movies);
            Assert.Equal(original.Movies[0].DashH264?.OriginalString, restored.Movies[0].DashH264?.OriginalString);
        }

        [Fact]
        public void DeserializeObject_ConverterInTheSettings_ReadsRequirements()
        {
            // Arrange.
            var converter = new RequirementsConverter();

            // Act.
            var actual = JsonConvert.DeserializeObject<Requirements>(@"{""minimum"":""4 GB RAM""}", converter);
            var missing = JsonConvert.DeserializeObject<Requirements>("[]", converter);

            // Assert.
            Assert.Equal("4 GB RAM", actual?.Minimum);
            Assert.Null(missing);
        }

        [Fact]
        public void SerializeObject_ConverterInTheSettings_WritesUnixTime()
        {
            // Arrange.
            var time = new DateTime(2023, 11, 14, 22, 13, 20, DateTimeKind.Utc);
            var converter = new EpochToDateTimeConverter();

            // Act.
            var json = JsonConvert.SerializeObject(time, converter);

            // Assert.
            Assert.Equal("1700000000", json);
            Assert.Equal(time, JsonConvert.DeserializeObject<DateTime>(json, converter));
        }
    }
}
