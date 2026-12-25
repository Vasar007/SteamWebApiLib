using System;
using System.Threading.Tasks;
using SteamWebApiLib.IntegrationTests.Infrastructure;
using SteamWebApiLib.Models.Requests;
using Xunit;

namespace SteamWebApiLib.IntegrationTests.News;

public sealed class NewsTests : LiveTest
{
    private const Int32 TeamFortress2 = 440;
    // The items before a fixed date stay the same, but the newest ones change each week.
    private static readonly DateTimeOffset EndDate = new(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public NewsTests(SteamFixture steam)
        : base(steam)
    {
    }

    [LiveFact]
    public async Task GetAppNewsAsync_ShortNewsList_ReturnsRequestedCountAndTotal()
    {
        // Arrange.
        const Int32 count = 5;
        var request = new GetNewsRequest(TeamFortress2) { Count = count, MaxLength = 100, EndDate = EndDate };

        // Act.
        var news = await Steam.Client.GetAppNewsAsync(request);

        // Assert.
        Assert.Equal(TeamFortress2, news.AppId);
        Assert.True(news.Count > 1000);
        Assert.NotNull(news.NewsItems);
        Assert.Equal(count, news.NewsItems.Length);
        Assert.All(news.NewsItems, item =>
        {
            Assert.False(String.IsNullOrWhiteSpace(item.Title));
            Assert.True(Uri.TryCreate(item.Url, UriKind.Absolute, out _));
            // Steam does not count the links in the text and an ellipsis at its end.
            Assert.InRange(item.Contents?.Length ?? 0, 0, 110);
        });
    }

    [LiveFact]
    public async Task GetAppNewsAsync_OlderNews_ReturnsPatchNotesBeforeDate()
    {
        // Arrange.
        var request = new GetNewsRequest(TeamFortress2) { EndDate = EndDate };

        // Act.
        var news = await Steam.Client.GetAppNewsAsync(request);

        // Assert.
        Assert.NotNull(news.NewsItems);
        Assert.NotEmpty(news.NewsItems);
        Assert.All(news.NewsItems, item => Assert.InRange(item.Date, EndDate.AddYears(-1), EndDate));
        Assert.Contains(news.NewsItems, item => item.Tags is { } tags && Array.IndexOf(tags, "patchnotes") >= 0);
    }
}
