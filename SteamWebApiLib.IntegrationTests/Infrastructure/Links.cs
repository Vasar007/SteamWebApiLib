using System;

namespace SteamWebApiLib.IntegrationTests.Infrastructure;

internal static class Links
{
    public static Boolean IsHttps(Uri? link) => link is { IsAbsoluteUri: true } && link.Scheme == Uri.UriSchemeHttps;

    public static Boolean IsHttps(String? link) => Uri.TryCreate(link, UriKind.Absolute, out var parsed) && IsHttps(parsed);
}
