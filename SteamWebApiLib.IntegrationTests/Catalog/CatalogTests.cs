using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using SteamWebApiLib.IntegrationTests.Infrastructure;
using Xunit;

namespace SteamWebApiLib.IntegrationTests.Catalog;

public sealed class CatalogTests : LiveTest
{
    private const Int32 Portal2 = 620;
    private const Int32 CivilizationV = 8930;
    private const Int32 BraveNewWorld = 235580;
    private const Int32 LargestPage = 50_000;

    public CatalogTests(SteamFixture steam)
        : base(steam)
    {
    }

    [CatalogFact]
    public async Task GetAppListAsync_AllTypes_ReturnsGamesAndDownloadableContent()
    {
        // Act.
        var catalog = await Steam.Client.GetAppListAsync();

        // Assert.
        Assert.NotNull(catalog.Apps);
        Assert.Contains(catalog.Apps, app => app is { AppId: Portal2, Name: "Portal 2" });
        var ids = catalog.Apps.Select(app => app?.AppId ?? 0).ToArray();
        Assert.True(ids.Length > LargestPage);
        Assert.True(ids.SequenceEqual(ids.Distinct().Order()));
        Assert.Contains(CivilizationV, ids);
        Assert.Contains(BraveNewWorld, ids);
    }

    [CatalogFact]
    public async Task GetAppListAsync_GamesOnly_LeavesOutDownloadableContent()
    {
        // Arrange.
        using var client = Steam.CreateGamesOnlyClient();

        // Act.
        var catalog = await client.GetAppListAsync();

        // Assert.
        Assert.NotNull(catalog.Apps);
        var ids = catalog.Apps.Select(app => app?.AppId ?? 0).ToArray();
        Assert.True(ids.Length > LargestPage);
        Assert.True(ids.SequenceEqual(ids.Distinct().Order()));
        Assert.Contains(Portal2, ids);
        Assert.Contains(CivilizationV, ids);
        Assert.DoesNotContain(BraveNewWorld, ids);
    }

    [LiveFact]
    public async Task GetAppListAsync_WrongKey_ReportsStatusWithoutKey()
    {
        // Arrange.
        const String wrongKey = "0123456789abcdef0123456789abcdef";
        using var client = Steam.CreateClientWithKey(wrongKey);

        // Act.
        var error = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAppListAsync());

        // Assert.
        Assert.True(error.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden);
        Assert.DoesNotContain(wrongKey, error.ToString(), StringComparison.OrdinalIgnoreCase);
    }
}
