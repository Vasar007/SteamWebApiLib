using System.Threading.Tasks;
using Xunit;

namespace SteamWebApiLib.IntegrationTests.Infrastructure;

/// <summary>
/// Gives a test the shared client and pauses before each test.
/// </summary>
[Collection(SteamCollection.Name)]
public abstract class LiveTest : IAsyncLifetime
{
    protected SteamFixture Steam { get; }

    protected LiveTest(SteamFixture steam)
    {
        Steam = steam;
    }

    public Task InitializeAsync() => Steam.PauseAsync();

    public Task DisposeAsync() => Task.CompletedTask;
}
