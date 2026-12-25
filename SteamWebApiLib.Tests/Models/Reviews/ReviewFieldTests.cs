using System;
using System.Threading.Tasks;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;
using Xunit;

namespace SteamWebApiLib.Tests.Models.Reviews;

public sealed class ReviewFieldTests
{
    // Steam sends the system memory as text.
    private const String Page = @"{""response"":{
        ""query_summary"":{""num_reviews"":2},""total_matching"":4294967295,""day_range_used"":365,
        ""reviews"":[
            {
                ""recommendationid"":""1"",""refunded"":true,""primarily_steam_deck"":true,
                ""developer_response"":""Thank you."",""timestamp_dev_responded"":1700000000,
                ""author"":{""steamid"":""76561198000012345"",""playtime_forever"":600,""playtime_at_review"":489,""deck_playtime_at_review"":300},
                ""hardware"":{
                    ""os"":""Windows 11"",""cpu_name"":""Test CPU"",""adapter_description"":""Test GPU"",
                    ""system_ram"":""31849"",""vram_size"":11997
                }
            },
            {""recommendationid"":""2"",""author"":{""steamid"":""76561198000012346""}}
        ]
    }}";

    public ReviewFieldTests()
    {
    }

    [Fact]
    public async Task GetReviewsAsync_DetailedReview_ReturnsDeveloperAnswerPlayTimeAndHardware()
    {
        // Arrange.
        using var fixture = new ReviewsFixture(Page);

        // Act.
        var page = await fixture.Client.GetReviewsAsync(new GetReviewsRequest(440));

        // Assert.
        Assert.Equal(4294967295, page.TotalMatching);
        Assert.Equal(365, page.DayRangeUsed);
        Assert.NotNull(page.Reviews);

        var detailed = page.Reviews[0];
        Assert.True(detailed.Refunded);
        Assert.True(detailed.PrimarilySteamDeck);
        Assert.Equal("Thank you.", detailed.DeveloperResponse);
        Assert.Equal(new DateTimeOffset(2023, 11, 14, 22, 13, 20, TimeSpan.Zero), detailed.DeveloperResponded);
        Assert.Equal(new TimeSpan(8, 9, 0), detailed.Author?.PlayTimeAtReview);
        Assert.Equal(new TimeSpan(5, 0, 0), detailed.Author?.DeckPlayTimeAtReview);
        Assert.Equal("Windows 11", detailed.Hardware?.OperatingSystem);
        Assert.Equal("Test CPU", detailed.Hardware?.Processor);
        Assert.Equal("Test GPU", detailed.Hardware?.GraphicsCard);
        Assert.Equal(31849, detailed.Hardware?.SystemMemory);
        Assert.Equal(11997, detailed.Hardware?.VideoMemory);

        var brief = page.Reviews[1];
        Assert.False(brief.Refunded);
        Assert.Null(brief.DeveloperResponse);
        Assert.Null(brief.DeveloperResponded);
        Assert.Null(brief.Hardware);
    }
}
