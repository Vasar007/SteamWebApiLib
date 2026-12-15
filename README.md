# SteamWebApiLib

[![nuget](https://img.shields.io/nuget/v/SteamWebApiLib.svg)](https://www.nuget.org/packages/SteamWebApiLib)
[![License](https://img.shields.io/hexpm/l/plug.svg)](https://github.com/Vasar007/SteamWebApiLib/blob/master/LICENSE)
[![AppVeyor branch](https://img.shields.io/appveyor/ci/Vasar007/SteamWebApiLib/master.svg)](https://ci.appveyor.com/project/Vasar007/steamwebapiLib)
[![FOSSA Status](https://app.fossa.io/api/projects/git%2Bgithub.com%2FVasar007%2FSteamWebApiLib.svg?type=shield)](https://app.fossa.io/projects/git%2Bgithub.com%2FVasar007%2FSteamWebApiLib?ref=badge_shield)

SteamWepApiLib is a .NET wrapper for the Steam API. It provides a set of methods to retrieve various data from the Steam API. Library can interact with Steam Strorefront API and Steam Web API (each API provides a different set of data).

Valve documents the [Steam Store catalog][catalog]. Some other methods rely
on unofficial documentation and examples.

## Installation

Install [NuGet package](https://www.nuget.org/packages/SteamWebApiLib).

## Usage examples

`GetAppListAsync` now requires a [Steam Web API key][keys]. Set
`SteamApiConfig.ApiKey` to the 32 hexadecimal digits of your key. Keep
`SteamPoweredBaseUrl` at its default value of `https://api.steampowered.com`.
The client sends the key only in the `x-webapi-key` header for the catalog.
It refuses redirects for these requests. Keep the key out of source control.

The client reads all pages of games, DLC, software, videos and hardware.
If a page fails, the call throws an exception and returns no partial list.
Without the `STEAM_WEB_API_KEY` environment variable, the example skips
the catalog. The other methods work without a key.

[catalog]: https://partner.steamgames.com/doc/webapi/IStoreService#GetAppList
[keys]: https://partner.steamgames.com/doc/webapi_overview/auth

```cs
using System;
using System.Threading.Tasks;
using SteamWebApiLib;
using SteamWebApiLib.Models.AppDetails;
using SteamWebApiLib.Models.BriefInfo;
using SteamWebApiLib.Models.Featured;
using SteamWebApiLib.Models.FeaturedCategories;
using SteamWebApiLib.Models.PackageDetails;

private static async Task Examples()
{
    var config = new SteamApiConfig
    {
        ApiKey = Environment.GetEnvironmentVariable("STEAM_WEB_API_KEY"),
    };
    using (var client = new SteamApiClient(config))
    {
        await ShowStoreExamples(client);

        if (!string.IsNullOrWhiteSpace(config.ApiKey))
        {
            SteamAppBriefInfoList catalog = await client.GetAppListAsync();
            Console.WriteLine($"Got {catalog.Apps.Length} items.");
        }
    }
}

private static async Task ShowStoreExamples(SteamApiClient steamApiClient)
{
    // Get details for SteamApp with ID 292030 (The Witcher 3: Wild Hunt).
    SteamApp steamApp1 = await steamApiClient.GetSteamAppAsync(292030);
    Console.WriteLine($"Got response for {steamApp1.Name}.");

    // Get details for SteamApp with same ID for region US.
    SteamApp steamApp2 = await steamApiClient.GetSteamAppAsync(292030, CountryCode.USA);
    Console.WriteLine($"Got response for {steamApp2.Name}.");

    // Get details for Package with ID 68179 (Don't Starve Together).
    PackageInfo package1 = await steamApiClient.GetPackageInfoAsync(68179);
    Console.WriteLine($"Got response for {package1.Name}.");

    // Get details for Package with same ID for region JP.
    PackageInfo package2 = await steamApiClient.GetPackageInfoAsync(68179, CountryCode.Japan);
    Console.WriteLine($"Got response for {package2.Name}.");

    // Get a list of featured games.
    FeaturedApps featured1 = await steamApiClient.GetFeaturedAppsAsync();
    Console.WriteLine($"Got {featured1.FeaturedWin.Length.ToString()} items for Windows.");

    // Get a list of featured games for region DE.
    FeaturedApps featured2 = await steamApiClient.GetFeaturedAppsAsync(CountryCode.Germany);
    Console.WriteLine($"Got {featured2.FeaturedWin.Length.ToString()} items for Windows.");

    // Get a list of featured games grouped by category.
    FeaturedCategories featuredCategories1 = await steamApiClient.GetFeaturedCategoriesAsync();
    Console.WriteLine($"Got {featuredCategories1.TopSellers.Items.Length.ToString()} top sellers items.");

    // Get a list of featured games grouped by category for region US.
    FeaturedCategories featuredCategories2 = await steamApiClient.GetFeaturedCategoriesAsync(CountryCode.USA);
    Console.WriteLine($"Got {featuredCategories2.TopSellers.Items.Length.ToString()} top sellers items.");
}
```

## Dependencies

Target .NET Standard 2.0 and version of C# is 7.1. Project uses further dependencies:

- Newtonsoft.Json v12.0.2;
- Polly v7.1.0.

You can install dependencies using NuGet package manager. Also all dependensies and this project have NuGet packages.

## Additional info

As a basis for project were taken [SteamStorefrontAPI](https://github.com/mmuffins/SteamStorefrontAPI) and [Narochno.Steam](https://github.com/Narochno/Narochno.Steam/).

## License information

This project is licensed under the terms of the [Apache License 2.0](LICENSE).


[![FOSSA Status](https://app.fossa.io/api/projects/git%2Bgithub.com%2FVasar007%2FSteamWebApiLib.svg?type=large)](https://app.fossa.io/projects/git%2Bgithub.com%2FVasar007%2FSteamWebApiLib?ref=badge_large)

### Third party software and libraries used

#### [Newtonsoft.Json](https://github.com/JamesNK/Newtonsoft.Json)

Copyright © 2007 James Newton-King

License: [MIT](https://github.com/JamesNK/Newtonsoft.Json/blob/master/LICENSE.md)
