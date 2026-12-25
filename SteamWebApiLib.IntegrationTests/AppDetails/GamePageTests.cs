using System;
using System.Threading.Tasks;
using SteamWebApiLib.Exceptions;
using SteamWebApiLib.IntegrationTests.Infrastructure;
using Xunit;

namespace SteamWebApiLib.IntegrationTests.AppDetails;

public sealed class GamePageTests : LiveTest
{
    private const Int32 Portal2 = 620;
    private const Int32 TeamFortress2 = 440;
    private const Int32 CivilizationV = 8930;
    private const Int32 BraveNewWorld = 235580;

    public GamePageTests(SteamFixture steam)
        : base(steam)
    {
    }

    [LiveFact]
    public async Task GetSteamAppAsync_PaidGame_ReturnsContentOfStorePage()
    {
        // Act.
        var game = await Steam.Client.GetSteamAppAsync(Portal2, CountryCode.USA, Language.English);

        // Assert.
        Assert.Equal(Portal2, game.SteamAppId);
        Assert.Equal("game", game.Type);
        Assert.Equal("Portal 2", game.Name);
        Assert.False(game.IsFree);
        Assert.Contains("Valve", game.Developers ?? []);
        Assert.False(String.IsNullOrWhiteSpace(game.ShortDescription));
        Assert.True(game.Platforms?.Windows);
        Assert.Contains("OS", game.PcRequirements?.Minimum);
        Assert.False(game.ReleaseDate?.ComingSoon);
        Assert.Contains("2011", game.ReleaseDate?.Date);
        Assert.InRange(game.Metacritic?.Score ?? 0, 90, 100);
        Assert.True(Links.IsHttps(game.Metacritic?.Url));
        Assert.True(game.Achievements?.Total >= 50);
        Assert.NotEmpty(game.Achievements.Highlighted ?? []);

        // The store sends cents, and the model has dollars.
        Assert.Equal("USD", game.PriceOverview?.Currency);
        Assert.InRange(game.PriceOverview?.Initial ?? 0, 1, 100);
        Assert.InRange(game.PriceOverview?.Final ?? 0, 0.01, game.PriceOverview?.Initial ?? 0);
    }

    [LiveFact]
    public async Task GetSteamAppAsync_GameWithMedia_ReturnsUsableLinks()
    {
        // Act.
        var game = await Steam.Client.GetSteamAppAsync(CivilizationV);

        // Assert.
        Assert.True(Links.IsHttps(game.HeaderImage));
        Assert.True(Links.IsHttps(game.CapsuleImage));
        Assert.True(Links.IsHttps(game.BackgroundRaw));
        Assert.NotNull(game.Screenshots);
        Assert.NotEmpty(game.Screenshots);
        Assert.All(game.Screenshots, screenshot =>
        {
            Assert.True(Links.IsHttps(screenshot.PathThumbnail));
            Assert.True(Links.IsHttps(screenshot.PathFull));
        });
        Assert.NotNull(game.Movies);
        Assert.NotEmpty(game.Movies);
        Assert.All(game.Movies, movie =>
        {
            Assert.True(Links.IsHttps(movie.Thumbnail));
            Assert.True(Links.IsHttps(movie.DashH264));
            Assert.True(Links.IsHttps(movie.HlsH264));
        });
    }

    [LiveFact]
    public async Task GetSteamAppAsync_FreeGame_HasNoPrice()
    {
        // Act.
        var game = await Steam.Client.GetSteamAppAsync(TeamFortress2, CountryCode.USA);

        // Assert.
        Assert.Equal("Team Fortress 2", game.Name);
        Assert.True(game.IsFree);
        Assert.Null(game.PriceOverview);
    }

    [LiveFact]
    public async Task GetSteamAppAsync_DownloadableContent_LeadsToBaseGameAndBack()
    {
        // Act.
        var content = await Steam.Client.GetSteamAppAsync(BraveNewWorld);
        Assert.NotNull(content.FullGame);
        await Steam.PauseAsync();
        var game = await Steam.Client.GetSteamAppAsync(content.FullGame.AppId);

        // Assert.
        Assert.Equal("dlc", content.Type);
        Assert.Equal(CivilizationV, game.SteamAppId);
        Assert.Equal("game", game.Type);
        Assert.Null(game.FullGame);
        Assert.Contains(BraveNewWorld, game.DLC ?? []);
    }

    [LiveFact]
    public async Task GetSteamAppAsync_TwoCountries_ReturnsLocalCurrencyAndLanguage()
    {
        // Act.
        var american = await Steam.Client.GetSteamAppAsync(Portal2, CountryCode.USA, Language.English);
        await Steam.PauseAsync();
        var german = await Steam.Client.GetSteamAppAsync(Portal2, CountryCode.Germany, Language.German);

        // Assert.
        Assert.Equal(american, german);
        Assert.Equal("USD", american.PriceOverview?.Currency);
        Assert.Equal("EUR", german.PriceOverview?.Currency);
        Assert.Contains(american.Genres ?? [], genre => genre.Description == "Adventure");
        Assert.Contains(german.Genres ?? [], genre => genre.Description == "Abenteuer");
    }

    [LiveFact]
    public async Task GetSteamAppAsync_UnknownApp_ThrowsBadRequest()
    {
        // Act and assert.
        await Assert.ThrowsAsync<SteamApiBadRequestException>(() => Steam.Client.GetSteamAppAsync(Int32.MaxValue));
    }
}
