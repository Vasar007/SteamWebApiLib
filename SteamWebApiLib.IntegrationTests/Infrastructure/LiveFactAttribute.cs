using Xunit;

namespace SteamWebApiLib.IntegrationTests.Infrastructure;

/// <summary>
/// Marks a test that calls the live Steam service. It runs only if STEAM_LIVE_TESTS is 1.
/// </summary>
public sealed class LiveFactAttribute : FactAttribute
{
    public LiveFactAttribute()
    {
        if (!LiveSettings.IsEnabled)
        {
            Skip = $"Set {LiveSettings.SwitchName} to 1 to call the live Steam service.";
        }
    }
}
