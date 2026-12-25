# SteamWebApiLib

[![NuGet version]][gallery] [![Build on master]][ci] [![CodeQL on master]][scan]

SteamWebApiLib is a .NET client for the Steam Store and the Steam Web API.
Look up games, packages, prices, news and reviews without an API key.
With a Steam Web API key you can also load the catalog of all apps.

## Look up a game

Add the package to a .NET 10 console project.

```sh
dotnet add package SteamWebApiLib
```

Replace the contents of `Program.cs` with this example.

```csharp
using System;
using SteamWebApiLib;

using var client = new SteamApiClient();
var game = await client.GetSteamAppAsync(440);
Console.WriteLine(game.Name);
```

Run `dotnet run`. Your program asks Steam for the store page of app 440
and prints `Team Fortress 2`.

In a larger application, [share one client][lifetime] for all calls.

## Guides

- [Read store pages, packages and prices][store]
- [Read reviews][reviews]
- [Read news][news]
- [Load the catalog of all apps][catalog]
- [Set up the client: lifetime, limits, errors and tests][settings]
- [Upgrade to a new version][upgrade]
- [Build and test the source][build]
- [Find the Steam documentation for a change][steamapi]
- [Publish a release][release]
- [Learn how the Steam services work][steam] on the wiki
- [See the performance studies][studies] on the wiki
- [Read the release notes][releases]

## License and credits

[![Apache License 2.0][license-badge]][license] [![FOSSA Status][fossa]][report]

The project draws on [SteamStorefrontAPI] and [Narochno.Steam].
See the [library project][project]
for dependency versions. Newtonsoft.Json is © 2007 James Newton-King
and uses the [MIT license][mit].

[license-badge]: https://img.shields.io/github/license/Vasar007/SteamWebApiLib
[license]: https://github.com/Vasar007/SteamWebApiLib/blob/master/LICENSE
[fossa]: https://app.fossa.io/api/projects/git%2Bgithub.com%2FVasar007%2FSteamWebApiLib.svg?type=shield
[report]: https://app.fossa.io/projects/git%2Bgithub.com%2FVasar007%2FSteamWebApiLib?ref=badge_shield
[SteamStorefrontAPI]: https://github.com/mmuffins/SteamStorefrontAPI
[Narochno.Steam]: https://github.com/Narochno/Narochno.Steam
[project]: https://github.com/Vasar007/SteamWebApiLib/blob/master/SteamWebApiLib/SteamWebApiLib.csproj
[mit]: https://github.com/JamesNK/Newtonsoft.Json/blob/master/LICENSE.md

[nuget version]: https://img.shields.io/nuget/v/SteamWebApiLib.svg
[build on master]: https://github.com/Vasar007/SteamWebApiLib/actions/workflows/build.yml/badge.svg?branch=master
[codeql on master]: https://github.com/Vasar007/SteamWebApiLib/actions/workflows/codeql-analysis.yml/badge.svg?branch=master
[gallery]: https://www.nuget.org/packages/SteamWebApiLib
[ci]: https://github.com/Vasar007/SteamWebApiLib/actions/workflows/build.yml?query=branch%3Amaster
[scan]: https://github.com/Vasar007/SteamWebApiLib/actions/workflows/codeql-analysis.yml?query=branch%3Amaster
[lifetime]: https://github.com/Vasar007/SteamWebApiLib/blob/master/Docs/SteamWebApiLib%20-%20Client%20Settings.md#share-one-client
[store]: https://github.com/Vasar007/SteamWebApiLib/blob/master/Docs/SteamWebApiLib%20-%20Store%20and%20Prices.md
[reviews]: https://github.com/Vasar007/SteamWebApiLib/blob/master/Docs/SteamWebApiLib%20-%20Reviews.md
[news]: https://github.com/Vasar007/SteamWebApiLib/blob/master/Docs/SteamWebApiLib%20-%20News.md
[catalog]: https://github.com/Vasar007/SteamWebApiLib/blob/master/Docs/SteamWebApiLib%20-%20Catalog.md
[settings]: https://github.com/Vasar007/SteamWebApiLib/blob/master/Docs/SteamWebApiLib%20-%20Client%20Settings.md
[upgrade]: https://github.com/Vasar007/SteamWebApiLib/blob/master/Docs/SteamWebApiLib%20-%20Upgrading.md
[build]: https://github.com/Vasar007/SteamWebApiLib/blob/master/Docs/SteamWebApiLib%20-%20Build%20and%20Test.md
[steamapi]: https://github.com/Vasar007/SteamWebApiLib/blob/master/Docs/SteamWebApiLib%20-%20Steam%20API.md
[release]: https://github.com/Vasar007/SteamWebApiLib/blob/master/Docs/SteamWebApiLib%20-%20Releases.md
[steam]: https://github.com/Vasar007/SteamWebApiLib/wiki/Working-with-Steam
[studies]: https://github.com/Vasar007/SteamWebApiLib/wiki/Performance-Optimization-and-Bug-Hunting
[releases]: https://github.com/Vasar007/SteamWebApiLib/releases
