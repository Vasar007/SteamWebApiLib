# SteamWebApiLib

[![NuGet version]][gallery] [![Build on master]][ci] [![CodeQL on master]][scan]

SteamWebApiLib lets a .NET app look up Steam games, packages, news and
reviews. You can fetch store details without an API key.

## Look up a game

Add the package to a .NET 10 console project.

```sh
dotnet add package SteamWebApiLib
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

Create one client and share it for the whole life of the application. In an
application with dependency injection, register it as a singleton. The client
is safe for calls from several threads. The [console sample][sample] shows
how to select a country or request package details. A missing
`PriceOverview` means that Steam supplied no price. A final price of
zero is a valid amount.

The public models describe missing fields with nullable annotations.
Before you read a price, release date or list of genres, handle a missing
value. For catalog data and featured items, a list can contain null entries.

To try unreleased code, clone this repository and reference the
[library project][project]. For applications older than .NET 10,
[NuGet 1.1.0][nuget] targets .NET Standard 2.0 but predates the catalog
and price fixes. Its review requests no longer work.

## Read reviews

`GetReviewsAsync` returns one page of reviews and needs no key. Pass the
cursor of each page to the next request until the list is empty. Reviews
need a version after 2.0.0, because Steam no longer serves the address
that older versions use.

```csharp
using System;
using SteamWebApiLib;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Models.Reviews;

using var client = new SteamApiClient();
var request = new GetReviewsRequest(440)
{
    Filter = ReviewFilter.Recent,
    ReviewsPerPage = 100,
};
ReviewsResponse page;
do
{
    page = await client.GetReviewsAsync(request);
    foreach (var review in page.Reviews!)
    {
        Console.WriteLine(review.Comment);
    }
    request.Cursor = page.Cursor;
}
while (page.Reviews.Count > 0);
```

Use the `Recent` or `Updated` filter to read all reviews. With the default
order Steam always finds more reviews, so this loop would not end. To read
only a part of the reviews, set `CreatedFrom` and `CreatedTo`. Steam leaves
out off-topic reviews. To get them too, set `IncludeOffTopicActivity`. If you
send too many requests, Steam answers with HTTP 429. Steam no longer
accepts a start offset. A request with a nonzero offset but no cursor
throws `NotSupportedException`.

## Set limits

`SteamApiConfig.Timeout` limits the wait for the headers of each attempt and
then for the body. The default is 100 seconds. The client retries a response
with a status of 500 or higher. Set `RetryAttempts` to zero to turn this off.
Pass a cancellation token to limit the whole call.

The library does not support trimming and Native AOT, because Newtonsoft.Json
creates the models by reflection. For a trimmed application, keep the whole
library with `<TrimmerRootAssembly Include="SteamWebApiLib" />`.

## Load the catalog

Only `GetAppListAsync` needs a [Steam Web API key][keys]. Set
`SteamApiConfig.ApiKey` from a secret source. The console sample reads
`STEAM_WEB_API_KEY`. If the variable is blank, it skips the catalog.

Keep the default Web API address in [SteamApiConfig][config]. The
[client] sends the key in a header only to the [Steam catalog][catalog]
and refuses redirects. If any page fails, the call throws an exception
without returning a partial list.

The default catalog includes games, downloadable content, software,
videos and hardware. Set `SteamApiConfig.CatalogGamesOnly` to `true`
for games alone. Each call uses the same filter on every page and
starts at the beginning of the catalog.

For a failed HTTP response, inspect `HttpRequestException.StatusCode`.
Invalid pages raise `SteamApiBadRequestException`. Pass a cancellation
token to stop the request or the retry delay. Update your cache only
after the call returns the complete list.

### Supply a test transport

Use `SteamApiClient.CreateWithHandlers(config, handler, catalogHandler)`
with two independent, trusted handler chains. Only the catalog handler
receives the key. Use a synthetic 32-digit hexadecimal key for offline
tests. Keep the default catalog origin even with a test transport.

Disable cookies and redirects on the catalog transport. Custom handlers
must preserve the destination and keep the key out of logs. After the
factory returns, the client owns both chains. Do not reuse or change
them. If construction fails, dispose of both handlers yourself.

## Run the offline tests

The [tests] use local responses and need no key. Install the .NET 10
SDK and run this command from the repository root.

```sh
dotnet test SteamWebApiLib.sln -c Release
```

## Contribute and release

Start a branch from `master` and open a pull request to `master`.
See [CI and NuGet releases][release] to find a test package, publish a
version or recover a failed upload.

## License and credits

[![Apache License 2.0][license-badge]][license] [![FOSSA Status][fossa]][report]

[license-badge]: https://img.shields.io/github/license/Vasar007/SteamWebApiLib
[license]: https://github.com/Vasar007/SteamWebApiLib/blob/master/LICENSE
[fossa]: https://app.fossa.io/api/projects/git%2Bgithub.com%2FVasar007%2FSteamWebApiLib.svg?type=shield
[report]: https://app.fossa.io/projects/git%2Bgithub.com%2FVasar007%2FSteamWebApiLib?ref=badge_shield

The project draws on [SteamStorefrontAPI] and [Narochno.Steam].
See the [library project][project]
for dependency versions. Newtonsoft.Json is © 2007 James Newton-King
and uses the [MIT license][mit].

[nuget version]: https://img.shields.io/nuget/v/SteamWebApiLib.svg
[build on master]: https://github.com/Vasar007/SteamWebApiLib/actions/workflows/build.yml/badge.svg?branch=master
[codeql on master]: https://github.com/Vasar007/SteamWebApiLib/actions/workflows/codeql-analysis.yml/badge.svg?branch=master
[gallery]: https://www.nuget.org/packages/SteamWebApiLib
[nuget]: https://www.nuget.org/packages/SteamWebApiLib/1.1.0
[ci]: https://github.com/Vasar007/SteamWebApiLib/actions/workflows/build.yml?query=branch%3Amaster
[scan]: https://github.com/Vasar007/SteamWebApiLib/actions/workflows/codeql-analysis.yml?query=branch%3Amaster
[project]: https://github.com/Vasar007/SteamWebApiLib/blob/master/SteamWebApiLib/SteamWebApiLib.csproj
[client]: https://github.com/Vasar007/SteamWebApiLib/blob/master/SteamWebApiLib/SteamApiClient.cs
[config]: https://github.com/Vasar007/SteamWebApiLib/blob/master/SteamWebApiLib/SteamApiConfig.cs
[sample]: https://github.com/Vasar007/SteamWebApiLib/blob/master/SteamWebApiLib.ConsoleApp/Program.cs
[tests]: https://github.com/Vasar007/SteamWebApiLib/blob/master/SteamWebApiLib.Tests/SteamWebApiLib.Tests.csproj
[release]: https://github.com/Vasar007/SteamWebApiLib/blob/master/RELEASING.md#follow-a-build
[catalog]: https://partner.steamgames.com/doc/webapi/IStoreService#GetAppList
[keys]: https://partner.steamgames.com/doc/webapi_overview/auth
[SteamStorefrontAPI]: https://github.com/mmuffins/SteamStorefrontAPI
[Narochno.Steam]: https://github.com/Narochno/Narochno.Steam
[mit]: https://github.com/JamesNK/Newtonsoft.Json/blob/master/LICENSE.md
