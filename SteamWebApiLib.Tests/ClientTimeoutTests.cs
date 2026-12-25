using System;
using System.Threading.Tasks;
using SteamWebApiLib;
using SteamWebApiLib.Tests.Helpers.Stubs.Http;
using Xunit;

namespace SteamWebApiLib.Tests;

public sealed class ClientTimeoutTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan Watchdog = TimeSpan.FromSeconds(10);

    public ClientTimeoutTests()
    {
    }

    [Fact]
    public async Task GetFeaturedAppsAsync_BodyNeverArrives_StopsAfterTheConfiguredTime()
    {
        // Arrange.
        using var fixture = SteamClientFixture.ForUnfinishedBodies(Limit);

        // Act.
        var error = await Assert.ThrowsAsync<TaskCanceledException>(() => fixture.Client.GetFeaturedAppsAsync().WaitAsync(Watchdog));

        // Assert.
        Assert.IsType<TimeoutException>(error.InnerException);
    }

    [Fact]
    public async Task GetAppListAsync_BodyNeverArrives_StopsAfterTheConfiguredTime()
    {
        // Arrange.
        using var fixture = SteamClientFixture.ForUnfinishedBodies(Limit);

        // Act.
        var error = await Assert.ThrowsAsync<TaskCanceledException>(() => fixture.Client.GetAppListAsync().WaitAsync(Watchdog));

        // Assert.
        Assert.IsType<TimeoutException>(error.InnerException);
    }

    [Fact]
    public void Constructor_ZeroTimeout_ThrowsArgumentOutOfRange()
    {
        // Act & Assert.
        Assert.Throws<ArgumentOutOfRangeException>(() => new SteamApiClient(new SteamApiConfig { Timeout = TimeSpan.Zero }));
    }
}
