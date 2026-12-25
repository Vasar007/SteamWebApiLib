using System;
using System.Linq;
using System.Threading.Tasks;
using SteamWebApiLib.IntegrationTests.Infrastructure;
using Xunit;

namespace SteamWebApiLib.IntegrationTests.Featured;

public sealed class FeaturedTests : LiveTest
{
    public FeaturedTests(SteamFixture steam)
        : base(steam)
    {
    }

    [LiveFact]
    public async Task GetFeaturedAppsAsync_Windows_ReturnsAppsToShow()
    {
        // Act.
        var featured = await Steam.Client.GetFeaturedAppsAsync(CountryCode.USA);

        // Assert.
        Assert.NotNull(featured.FeaturedWin);
        Assert.NotEmpty(featured.FeaturedWin);
        Assert.All(featured.FeaturedWin, app =>
        {
            Assert.NotNull(app);
            Assert.True(app.Id > 0);
            Assert.False(String.IsNullOrWhiteSpace(app.Name));
            Assert.True(app.WindowsAvailable);
            Assert.True(Links.IsHttps(app.LargeCapsuleImage));
        });
    }

    [LiveFact]
    public async Task GetFeaturedCategoriesAsync_StoreFront_ReturnsTopSellersAndDiscounts()
    {
        // Act.
        var categories = await Steam.Client.GetFeaturedCategoriesAsync(CountryCode.USA);

        // Assert.
        Assert.NotEmpty(categories.NewReleases?.Items ?? []);
        Assert.NotEmpty(categories.ComingSoon?.Items ?? []);
        Assert.NotNull(categories.TopSellers?.Items);
        Assert.NotEmpty(categories.TopSellers.Items);
        Assert.All(categories.TopSellers.Items, app => Assert.False(String.IsNullOrWhiteSpace(app?.Name)));

        var discounts = categories.Specials?.Items?.Where(app => app?.Discounted == true).ToArray();
        Assert.NotNull(discounts);
        Assert.NotEmpty(discounts);
        Assert.All(discounts, app =>
        {
            Assert.Equal("USD", app?.Currency);
            Assert.InRange(app?.DiscountPercent ?? 0, 1, 100);
            Assert.True(app?.FinalPrice < app?.OriginalPrice);
        });
    }
}
