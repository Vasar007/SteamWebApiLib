using System;

namespace SteamWebApiLib;

/// <summary>
/// Reads the web addresses that Steam sends as text.
/// </summary>
internal static class WebLink
{
    /// <summary>
    /// Returns the address, or null if the text is not a full HTTP or HTTPS address.
    /// </summary>
    internal static Uri? Parse(string? text)
    {
        // The scheme check also rejects "/image.jpg", which Linux reads as an absolute file path.
        return Uri.TryCreate(text, UriKind.Absolute, out var link) &&
            (link.Scheme == Uri.UriSchemeHttps || link.Scheme == Uri.UriSchemeHttp)
            ? link
            : null;
    }
}
