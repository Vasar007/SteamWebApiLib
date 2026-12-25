using System;
using System.Linq;
using System.Threading.Tasks;
using SteamWebApiLib.IntegrationTests.Infrastructure;
using Xunit;

namespace SteamWebApiLib.IntegrationTests.PackageDetails;

public sealed class PackageTests : LiveTest
{
    private const Int32 OrangeBox = 469;
    private const Int32 HalfLife2 = 220;
    private const Int32 Portal = 400;

    public PackageTests(SteamFixture steam)
        : base(steam)
    {
    }

    [LiveFact]
    public async Task GetPackageInfoAsync_PackageWithSeveralGames_ReturnsGamesAndPrice()
    {
        // Act.
        var package = await Steam.Client.GetPackageInfoAsync(OrangeBox, CountryCode.USA);

        // Assert.
        Assert.Equal(OrangeBox, package.SteamPackageId);
        Assert.Equal("The Orange Box", package.Name);
        Assert.NotNull(package.Apps);
        var ids = package.Apps.Select(app => app.Id).ToArray();
        Assert.Contains(HalfLife2, ids);
        Assert.Contains(Portal, ids);
        Assert.True(package.Platforms?.Windows);

        // The store sends cents, and the model has dollars.
        Assert.Equal("USD", package.Price?.Currency);
        Assert.InRange(package.Price?.Initial ?? 0, 1, 100);
        Assert.InRange(package.Price?.Final ?? 0, 0.01, package.Price?.Initial ?? 0);
    }
}
