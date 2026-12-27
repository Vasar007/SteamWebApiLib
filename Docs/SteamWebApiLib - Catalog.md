# Catalog

`GetAppListAsync` returns the ID and the name of each app in the Steam Store. It is the only call that needs a key.

- [Set the key](#set-the-key)
- [Choose the types of apps](#choose-the-types-of-apps)
- [Refresh a saved catalog](#refresh-a-saved-catalog)
- [Time and memory](#time-and-memory)

## Set the key

[Get a Steam Web API key][key] first. Keep it out of the source code, for example in an environment variable or a secret store.

```csharp
using System;
using SteamWebApiLib;
using SteamWebApiLib.Exceptions;

using var client = new SteamApiClient(new SteamApiConfig
{
    ApiKey = Environment.GetEnvironmentVariable("STEAM_WEB_API_KEY"),
});
var catalog = await client.GetAppListAsync();
Console.WriteLine($"{catalog.Apps?.Length} apps");
```

The key has 32 hexadecimal digits. For a missing or malformed key, the call throws `InvalidOperationException` and sends no request.

The client sends the key in a header, only to `https://api.steampowered.com` and only for the catalog.
It does not follow redirects there. If `SteamPoweredBaseUrl` has another address, the call throws `InvalidOperationException`.

## Choose the types of apps

By default the catalog has games, downloadable content, software, videos and hardware.
For games alone, set `SteamApiConfig.CatalogGamesOnly` to `true`.

## Refresh a saved catalog

Each call reads the whole catalog from the start. The client reads it in pages and joins them.
If one page fails, the call throws an exception and returns no partial list.
Replace your saved catalog only after the call returns.

```csharp
try
{
    var fresh = await client.GetAppListAsync(token);
    saved = fresh.Apps;
}
catch (Exception error) when (error is HttpRequestException or SteamApiBadRequestException || error.InnerException is TimeoutException)
{
    Console.WriteLine($"Keep the saved catalog. {error.Message}");
}
```

A wrong key gives a failed HTTP status. An incomplete page gives `SteamApiBadRequestException`.
See [all errors](SteamWebApiLib%20-%20Client%20Settings.md#handle-errors).

## Time and memory

Since 2.1.0 the client asks for up to 50,000 apps in one request. This is the largest page that Steam allows.
If a page does not arrive in [the time limit](SteamWebApiLib%20-%20Client%20Settings.md#limit-the-time), set `SteamApiConfig.CatalogPageSize` to a smaller number. Each response is then smaller, but the catalog can need more requests.
For a value outside 1 to 50,000, the call throws `InvalidOperationException` and sends no request.
A test catalog of 206,930 apps needs 5 requests, and 21 with version 2.0.0.
The first load in a process needs more memory for a short time than in 2.0.0. The [study][study] has the numbers.

[key]: https://github.com/Vasar007/SteamWebApiLib/wiki/Working-with-Steam#get-and-keep-a-key
[study]: https://github.com/Vasar007/SteamWebApiLib/wiki/Performance-Responses-and-Catalog-Pages#first-catalog-load
