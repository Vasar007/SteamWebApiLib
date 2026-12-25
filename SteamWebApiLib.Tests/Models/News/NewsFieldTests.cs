using System;
using System.Threading.Tasks;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;
using Xunit;

namespace SteamWebApiLib.Tests.Models.News;

public sealed class NewsFieldTests
{
    private const Int32 AppId = 42;

    private const String News = @"{""appnews"":{""appid"":42,""count"":3998,""newsitems"":[
        {""gid"":""1"",""tags"":[""patchnotes"",""mod""]},{""gid"":""2""}
    ]}}";

    public NewsFieldTests()
    {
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
