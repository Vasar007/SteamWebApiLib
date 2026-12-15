# SteamWebApiLib

[![NuGet](https://img.shields.io/nuget/v/SteamWebApiLib.svg)][gallery]
[![AppVeyor](https://img.shields.io/appveyor/ci/Vasar007/SteamWebApiLib/master.svg)][ci]

SteamWebApiLib lets a .NET app look up Steam games, packages, news and
reviews. You can fetch store details without an API key.

## Look up a game

This guide covers the source in this repository. [NuGet 1.1.0][nuget]
predates the catalog and price fixes. To use those changes, clone this
repository and reference the [library project][project] from an app
that supports .NET Standard 2.0.

For example, place a console project next to the repository. From the
console project directory, run this command with the .NET SDK.

```sh
dotnet add reference ../SteamWebApiLib/SteamWebApiLib/SteamWebApiLib.csproj
```

Replace the contents of `Program.cs` with this example. Run `dotnet run`
to request a game from Steam and print its name.

```csharp
using System;
using System.Threading.Tasks;
using SteamWebApiLib;

internal static class Program
{
    private static async Task Main()
    {
        using (var client = new SteamApiClient())
        {
            var game = await client.GetSteamAppAsync(292030);
            Console.WriteLine(game.Name);
        }
    }
}
```

Reuse the client for multiple calls. The [console sample][sample] shows
how to select a country or request package details. A missing
`PriceOverview` means that Steam supplied no price. A final price of
zero is a valid amount.

## Load the catalog

Only `GetAppListAsync` needs a [Steam Web API key][keys]. Set
`SteamApiConfig.ApiKey` from a secret source. The console sample reads
`STEAM_WEB_API_KEY`. If the variable is blank, it skips the catalog.

Keep the default Web API address in [SteamApiConfig][config]. The
[client] sends the key in a header only to the [Steam catalog][catalog]
and refuses redirects. If any page fails, the call throws an exception
without returning a partial list.

## Run the offline tests

The [test project][tests] targets .NET Core 2.2. The tests use local
responses and need no key. With a newer runtime, follow the
[CI setup][ci-file] for runtime selection. Run this command at the
repository root.

```sh
dotnet test SteamWebApiLib.sln -c Release
```

## License and credits

See the [Apache 2.0 license](LICENSE). The project draws on
[SteamStorefrontAPI] and [Narochno.Steam]. See the [library project][project]
for dependency versions. Newtonsoft.Json is © 2007 James Newton-King
and uses the [MIT license][mit].

[![FOSSA Status](https://app.fossa.io/api/projects/git%2Bgithub.com%2FVasar007%2FSteamWebApiLib.svg?type=shield)](https://app.fossa.io/projects/git%2Bgithub.com%2FVasar007%2FSteamWebApiLib?ref=badge_shield)

[gallery]: https://www.nuget.org/packages/SteamWebApiLib
[nuget]: https://www.nuget.org/packages/SteamWebApiLib/1.1.0
[ci]: https://ci.appveyor.com/project/Vasar007/steamwebapilib
[project]: SteamWebApiLib/SteamWebApiLib.csproj
[client]: SteamWebApiLib/SteamApiClient.cs
[config]: SteamWebApiLib/SteamApiConfig.cs
[sample]: SteamWebApiLibConsoleApp/Program.cs
[tests]: SteamWebApiLibTests/SteamWebApiLibTests.csproj
[ci-file]: appveyor.yml
[catalog]: https://partner.steamgames.com/doc/webapi/IStoreService#GetAppList
[keys]: https://partner.steamgames.com/doc/webapi_overview/auth
[SteamStorefrontAPI]: https://github.com/mmuffins/SteamStorefrontAPI
[Narochno.Steam]: https://github.com/Narochno/Narochno.Steam
[mit]: https://github.com/JamesNK/Newtonsoft.Json/blob/master/LICENSE.md
