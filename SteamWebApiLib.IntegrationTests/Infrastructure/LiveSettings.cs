using System;

namespace SteamWebApiLib.IntegrationTests.Infrastructure;

internal static class LiveSettings
{
    public const String SwitchName = "STEAM_LIVE_TESTS";
    public const String KeyName = "STEAM_WEB_API_KEY";

    public static Boolean IsEnabled => Environment.GetEnvironmentVariable(SwitchName) == "1";

    public static String? ApiKey => Environment.GetEnvironmentVariable(KeyName);
}
