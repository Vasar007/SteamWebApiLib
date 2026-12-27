using System;
using System.Threading.Tasks;
using SteamWebApiLib;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;
using Xunit;

namespace SteamWebApiLib.Tests;

public sealed class ConnectionLifetimeTests
{
    public ConnectionLifetimeTests()
    {
    }

    [Fact]
    public async Task GetFeaturedAppsAsync_DefaultLifetime_ReusesTheConnection()
    {
        // Arrange.
        await using var fixture = new ReusableConnectionFixture(SteamResponses.FeaturedApps, new SteamApiConfig());

        // Act.
        await fixture.Client.GetFeaturedAppsAsync(fixture.Token);
        await fixture.Client.GetFeaturedAppsAsync(fixture.Token);

        // Assert.
        Assert.Equal(1, fixture.Connections);
    }

    [Fact]
    public async Task GetFeaturedAppsAsync_ZeroLifetime_OpensAConnectionForEachRequest()
    {
        // Arrange.
        var config = new SteamApiConfig { ConnectionLifetime = TimeSpan.Zero };
        await using var fixture = new ReusableConnectionFixture(SteamResponses.FeaturedApps, config);

        // Act.
        await fixture.Client.GetFeaturedAppsAsync(fixture.Token);
        await fixture.Client.GetFeaturedAppsAsync(fixture.Token);

        // Assert.
        Assert.Equal(2, fixture.Connections);
    }

    [Fact]
    public void Constructor_NegativeLifetime_ThrowsArgumentOutOfRange()
    {
        // Arrange.
        var config = new SteamApiConfig { ConnectionLifetime = TimeSpan.FromSeconds(-1) };

        // Act & Assert.
        Assert.Throws<ArgumentOutOfRangeException>(() => new SteamApiClient(config));
    }
}
