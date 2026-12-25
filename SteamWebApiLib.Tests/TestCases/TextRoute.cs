using System;
using System.Threading.Tasks;

namespace SteamWebApiLib.Tests.TestCases;

/// <summary>
/// A request with the templates of its address and response, and a way to read the text field of the result.
/// </summary>
public sealed record TextRoute(
    String Name,
    String AddressTemplate,
    String BodyTemplate,
    Func<SteamApiClient, Task<String?>> ReadTextAsync
) : NamedCase(Name)
{
    public String GetAddress(String basePath)
    {
        return AddressTemplate.Replace("$base", basePath);
    }

    public String GetBody(String text)
    {
        return BodyTemplate.Replace("$text", text);
    }
}
