using System;
using System.Text.Json;
using System.Threading.Tasks;
using SteamWebApiLib.Models.AppDetails;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;
using Xunit;

namespace SteamWebApiLib.Tests;

public sealed class StoreFieldTests
{
    private const Int32 AppId = 42;

    private const String App = @"{""$id"":{""success"":true,""data"":{
        ""steam_appid"":$id,""capsule_image"":""https://images.invalid/wide.jpg"",""capsule_imagev5"":""https://images.invalid/small.jpg"",
        ""background_raw"":""https://images.invalid/raw.jpg"",""metacritic"":{""score"":93,""url"":""http://scores.invalid/42""},
        ""content_descriptors"":{""ids"":[1,5],""notes"":""Contains violence.""},
        ""fullgame"":{""appid"":""620"",""name"":""Base game""},
        ""price_overview"":{""currency"":""EUR"",""initial"":4999,""final"":1999,""initial_formatted"":""49,99€"",""final_formatted"":""19,99€""},
        ""movies"":[{
            ""id"":7,""dash_av1"":""https://video.invalid/av1.mpd"",""dash_h264"":""https://video.invalid/h264.mpd"",
            ""hls_h264"":""https://video.invalid/h264.m3u8""
        }],
        ""achievements"":{""total"":2,""highlighted"":[
            {""name"":""First"",""localized_name"":""Erster"",""hidden"":1},{""name"":""Second"",""hidden"":0}
        ]}
    }}}";

    private const String News = @"{""appnews"":{""appid"":42,""count"":3998,""newsitems"":[
        {""gid"":""1"",""tags"":[""patchnotes"",""mod""]},{""gid"":""2""}
    ]}}";

    public StoreFieldTests()
    {
    }

    [Fact]
    public async Task GetSteamAppAsync_FullStorePage_ReturnsVideosImagesScoreAndPriceText()
    {
        // Arrange.
        using var fixture = ResponseFixture.ForJson("https://store.steampowered.com/api/appdetails?appids=42", App, AppId);

        // Act.
        var app = await fixture.Client.GetSteamAppAsync(AppId);

        // Assert.
        Assert.Equal(new Uri("https://images.invalid/wide.jpg"), app.CapsuleImage);
        Assert.Equal(new Uri("https://images.invalid/small.jpg"), app.CapsuleImageV5);
        Assert.Equal(new Uri("https://images.invalid/raw.jpg"), app.BackgroundRaw);
        Assert.Equal(93, app.Metacritic?.Score);
        Assert.Equal(new Uri("http://scores.invalid/42"), app.Metacritic?.Url);
        Assert.Equal(new[] { 1, 5 }, app.ContentDescriptors?.Ids);
        Assert.Equal("Contains violence.", app.ContentDescriptors?.Notes);
        Assert.Equal(620, app.FullGame?.AppId);
        Assert.Equal("Base game", app.FullGame?.Name);
        Assert.Equal("49,99€", app.PriceOverview?.InitialFormatted);
        Assert.Equal("19,99€", app.PriceOverview?.FinalFormatted);

        Assert.NotNull(app.Movies);
        var movie = Assert.Single(app.Movies);
        Assert.Equal(new Uri("https://video.invalid/av1.mpd"), movie.DashAv1);
        Assert.Equal(new Uri("https://video.invalid/h264.mpd"), movie.DashH264);
        Assert.Equal(new Uri("https://video.invalid/h264.m3u8"), movie.HlsH264);

        Assert.NotNull(app.Achievements?.Highlighted);
        Assert.Equal("Erster", app.Achievements.Highlighted[0].LocalizedName);
        Assert.True(app.Achievements.Highlighted[0].Hidden);
        Assert.False(app.Achievements.Highlighted[1].Hidden);
    }

    [Theory]
    [InlineData("")]
    [InlineData("http://")]
    [InlineData("not a link")]
    [InlineData("/images/wide.jpg")]
    [InlineData("//images.invalid/wide.jpg")]
    public async Task GetSteamAppAsync_InvalidAddress_ReturnsNullLinkAndTheRestOfTheApp(String address)
    {
        // Arrange.
        var body = $@"{{""42"":{{""success"":true,""data"":{{""steam_appid"":42,""name"":""Game"",""capsule_image"":""{address}""}}}}}}";
        using var fixture = ResponseFixture.ForJson("https://store.steampowered.com/api/appdetails?appids=42", body);

        // Act.
        var app = await fixture.Client.GetSteamAppAsync(AppId);

        // Assert.
        Assert.Null(app.CapsuleImage);
        Assert.Equal("Game", app.Name);
    }

    [Fact]
    public void Deserialize_AppFromAnotherSerializer_KeepsTheLinks()
    {
        // Arrange.
        var trailer = new Uri("https://video.invalid/h264.m3u8?t=1");
        var image = new Uri("https://images.invalid/wide.jpg");
        var app = new SteamApp { CapsuleImage = image, Movies = [new Movie { HlsH264 = trailer }] };

        // Act.
        var restored = JsonSerializer.Deserialize<SteamApp>(JsonSerializer.Serialize(app));

        // Assert.
        Assert.Equal(image, restored?.CapsuleImage);
        Assert.Equal(trailer, restored?.Movies?[0].HlsH264);
    }

    [Fact]
    public async Task GetAppNewsAsync_TaggedItem_ReturnsTagsAndTotalCount()
    {
        // Arrange.
        const String url = "https://api.steampowered.com/ISteamNews/GetNewsForApp/v0002/?format=json&appid=42";
        using var fixture = ResponseFixture.ForJson(url, News);

        // Act.
        var news = await fixture.Client.GetAppNewsAsync(new GetNewsRequest(AppId));

        // Assert.
        Assert.Equal(3998, news.Count);
        Assert.NotNull(news.NewsItems);
        Assert.Equal(new[] { "patchnotes", "mod" }, news.NewsItems[0].Tags);
        Assert.Null(news.NewsItems[1].Tags);
    }
}
