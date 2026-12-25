using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SteamWebApiLib.IntegrationTests.Infrastructure;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Models.Reviews;
using Xunit;

namespace SteamWebApiLib.IntegrationTests.Reviews;

public sealed class ReviewTests : LiveTest
{
    private const Int32 TeamFortress2 = 440;
    private const Int32 Portal2 = 620;
    private const Int32 LargestPage = 100;

    public ReviewTests(SteamFixture steam)
        : base(steam)
    {
    }

    [LiveFact]
    public async Task GetReviewsAsync_DateRange_ReturnsEachReviewOnceUntilEmptyPage()
    {
        // Arrange.
        const Int32 pageLimit = 10;
        var from = new DateTimeOffset(2020, 1, 2, 0, 0, 0, TimeSpan.Zero);
        var to = from.AddDays(1);
        var request = new GetReviewsRequest(Portal2)
        {
            Filter = ReviewFilter.Recent,
            ReviewsPerPage = LargestPage,
            CreatedFrom = from,
            CreatedTo = to,
        };
        var pages = new List<ReviewsResponse>();

        // Act.
        do
        {
            if (pages.Count > 0) await Steam.PauseAsync();
            pages.Add(await Steam.Client.GetReviewsAsync(request));
            request.Cursor = pages[^1].Cursor;
        }
        while (pages[^1].Reviews is { Count: > 0 } && pages.Count < pageLimit);

        // Assert.
        Assert.NotNull(pages[^1].Reviews);
        Assert.Empty(pages[^1].Reviews ?? []);
        var reviews = pages.SelectMany(page => page.Reviews ?? []).ToArray();
        Assert.True(reviews.Length > LargestPage);
        // Steam can count a review that it does not send.
        Assert.InRange(reviews.Length, pages[0].TotalMatching * 0.9, pages[0].TotalMatching);
        Assert.Distinct(reviews.Select(review => review.RecommendationId));
        Assert.All(reviews, review => Assert.InRange(review.Created, from, to));
    }

    [LiveFact]
    public async Task GetReviewsAsync_LargestPage_ReturnsScoreAndPlayerData()
    {
        // Arrange.
        var request = new GetReviewsRequest(TeamFortress2) { ReviewsPerPage = LargestPage };

        // Act.
        var page = await Steam.Client.GetReviewsAsync(request);

        // Assert.
        Assert.NotNull(page.Reviews);
        // Steam can leave out a few reviews of a page.
        Assert.InRange(page.Reviews.Count, LargestPage - 10, LargestPage);
        Assert.Equal(page.Reviews.Count, page.QuerySummary?.NumReviews);
        Assert.InRange(page.QuerySummary?.ReviewScore ?? 0, 1, 9);
        Assert.True(page.QuerySummary?.TotalPositive > 500_000);
        Assert.Equal(page.QuerySummary.TotalReviews, page.QuerySummary.TotalPositive + page.QuerySummary.TotalNegative);
        Assert.All(page.Reviews, review => Assert.True(review.Author?.SteamId > 0));
        Assert.Contains(page.Reviews, review => review.Author?.PlayTimeAtReview > TimeSpan.Zero);
        Assert.Contains(page.Reviews, review => review.Hardware is { SystemMemory: > 0, OperatingSystem.Length: > 0 });
    }

    [LiveFact]
    public async Task GetReviewsAsync_NegativeReviewsInOneLanguage_ReturnsOnlyThose()
    {
        // Arrange.
        var request = new GetReviewsRequest(TeamFortress2)
        {
            Filter = ReviewFilter.Recent,
            ReviewType = ReviewType.Negative,
            Language = "german",
        };

        // Act.
        var page = await Steam.Client.GetReviewsAsync(request);

        // Assert.
        Assert.NotNull(page.Reviews);
        Assert.NotEmpty(page.Reviews);
        Assert.All(page.Reviews, review =>
        {
            Assert.False(review.VotedUp);
            Assert.Equal(Language.German, review.Language);
        });
    }

    [LiveFact]
    public async Task GetReviewsAsync_FunnyOrder_StartsWithMostFunnyVotes()
    {
        // Arrange.
        var request = new GetReviewsRequest(TeamFortress2) { Filter = ReviewFilter.Funny };

        // Act.
        var page = await Steam.Client.GetReviewsAsync(request);

        // Assert.
        Assert.NotNull(page.Reviews);
        Assert.NotEmpty(page.Reviews);
        var votes = page.Reviews.Select(review => review.VotesFunny).ToArray();
        Assert.True(votes[0] > 0);
        Assert.Equal(votes.OrderDescending(), votes);
    }
}
