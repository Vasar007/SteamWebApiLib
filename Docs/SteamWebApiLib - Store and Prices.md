# Store pages and prices

Read the store page of an app, a package or the lists of featured items. These calls need no key.

- [Read an app](#read-an-app)
- [Choose the country and the language](#choose-the-country-and-the-language)
- [Read a price](#read-a-price)
- [Show a video](#show-a-video)
- [Read a package](#read-a-package)
- [Read featured items](#read-featured-items)

The examples use a `client` from [Client settings](SteamWebApiLib%20-%20Client%20Settings.md#share-one-client).
The [console sample][sample] calls each store method.

## Read an app

The app ID is the number in the address of a store page, such as `store.steampowered.com/app/292030`.

```csharp
var game = await client.GetSteamAppAsync(292030);
Console.WriteLine(game.Name);
Console.WriteLine(game.ReleaseDate?.Date ?? "No date");
foreach (var genre in game.Genres ?? [])
{
    Console.WriteLine(genre.Description);
}
```

Steam leaves out fields that do not fit an app. The library marks such properties as nullable.
Handle null before you read a price, a release date or a list.
For an ID that the store does not know, the call throws [`SteamApiBadRequestException`](SteamWebApiLib%20-%20Client%20Settings.md#handle-errors).

The [`SteamApp`][app] model lists all properties.
Since 2.1.0 it also has the Metacritic score, the content descriptors, the base game of a DLC and more images.

## Choose the country and the language

The country selects the prices and the currency. The language selects the texts.
Without them, Steam chooses both.

```csharp
var game = await client.GetSteamAppAsync(292030, CountryCode.Germany, Language.English);
```

To set only the language, pass `CountryCode.Unknown` for the country.
All store methods accept the same two arguments.

## Read a price

`Initial` is the price before a discount and `Final` is the price to pay. Both are in currency units, so 19.99 means 19.99 euros and not cents.

```csharp
if (game.IsFree)
{
    Console.WriteLine("Free");
}
else if (game.PriceOverview is { } price)
{
    Console.WriteLine($"{price.Final} {price.Currency}, discount {price.DiscountPercent} %");
}
else
{
    Console.WriteLine("No price in this country");
}
```

A missing `PriceOverview` means that Steam sent no price. It does not mean that the app is free.
A `Final` of zero is a valid price, for example with a discount of 100 %.
An `Initial` of zero can also mean that Steam left the value out. The [price study][prices] explains these cases.

Since 2.1.0, `InitialFormatted` and `FinalFormatted` hold the price as the store shows it, such as `19,99€`.
Without a discount, `InitialFormatted` is empty. For a package, both can be null.

## Show a video

Since 2.1.0, a movie has the addresses of its streams. DASH and HLS are two formats for video streams.

```csharp
foreach (var movie in game.Movies ?? [])
{
    Console.WriteLine($"{movie.Name}: {movie.HlsH264}");
}
```

Use `HlsH264`, `DashH264` or `DashAv1`, whichever your player supports. Each of them can be null.
Steam no longer fills the older `Webm` property.

The links that are new in 2.1.0 have the type `Uri`. If Steam sends an empty or invalid address, the property is null.
Older links, such as `HeaderImage`, are strings.

## Read a package

A package is a purchase option that contains one or more apps. `SteamApp.Packages` lists the package IDs of an app.

```csharp
var package = await client.GetPackageInfoAsync(68179);
Console.WriteLine($"{package.Name}: {package.Price?.Final} {package.Price?.Currency}");
foreach (var app in package.Apps ?? [])
{
    Console.WriteLine(app.Name);
}
```

## Read featured items

`GetFeaturedAppsAsync` returns the promoted items for each platform.
`GetFeaturedCategoriesAsync` returns the sections of the store, such as specials, top sellers and new releases.

```csharp
var categories = await client.GetFeaturedCategoriesAsync(CountryCode.USA);
foreach (var item in categories.TopSellers?.Items ?? [])
{
    if (item is null) continue;
    Console.WriteLine($"{item.Name}: {item.FinalPrice} {item.Currency}");
}
```

A list of featured items can contain null entries.

[app]: ../SteamWebApiLib/Models/AppDetails/SteamApp.cs
[sample]: ../SteamWebApiLib.ConsoleApp/Program.cs
[prices]: https://github.com/Vasar007/SteamWebApiLib/wiki/Bug-Hunting-Store-Prices#limits
