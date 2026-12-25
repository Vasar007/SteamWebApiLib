using System;
using Xunit;

namespace SteamWebApiLib.IntegrationTests.Infrastructure;

/// <summary>
/// Marks a live test that also needs a Steam Web API key in STEAM_WEB_API_KEY.
/// </summary>
public sealed class CatalogFactAttribute : FactAttribute
{
    public CatalogFactAttribute()
    {
        if (!LiveSettings.IsEnabled)
        {
            Skip = $"Set {LiveSettings.SwitchName} to 1 to call the live Steam service.";
        }
        else if (String.IsNullOrWhiteSpace(LiveSettings.ApiKey))
        {
            Skip = $"Set {LiveSettings.KeyName} to a Steam Web API key to load the catalog.";
        }
    }
}
