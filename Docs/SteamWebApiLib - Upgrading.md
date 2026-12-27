# Upgrade SteamWebApiLib

Use the [release notes][releases] to find a published version. After an update, rebuild your application.

- [From 2.0.0 to 2.1.0](#from-200-to-210)
- [From 1.1.0 to 2.0.0](#from-110-to-200)

## From 2.0.0 to 2.1.0

An application that uses 2.0.0 compiles and runs with 2.1.0. Some members give a compiler warning, and some calls give another result.

### Obsolete members

Steam no longer supports these members, or they do not do what their name says. Each use gives the warning CS0618.
If your project treats warnings as errors, replace them together with the update. The next major version removes them.

| Obsolete | Replacement |
| --- | --- |
| `GetReviewsRequest.StartOffset` | [`Cursor`](SteamWebApiLib%20-%20Reviews.md#read-all-reviews) |
| `ReviewAuthor.NumGamesOwned` | None. Steam no longer sends the number, so zero means unknown |
| `Movie.Webm` | [`DashAv1`, `DashH264` or `HlsH264`](SteamWebApiLib%20-%20Store%20and%20Prices.md#show-a-video) |
| `PackageInfo.FromJson` | `SteamApp.FromJson` for the JSON of an app, `GetPackageInfoAsync` for a package |

### Review requests

`GetReviewsAsync` works again, because it uses the current Steam service.
If you use a proxy, a test transport or your own base address, change these points:

| | 2.0.0 | 2.1.0 |
| --- | --- | --- |
| Base address | `SteamStoreBaseUrl` | `SteamPoweredBaseUrl` |
| Path | `/appreviews/<app ID>` | `/IUserReviewsService/GetAppReviews/v1/` |
| Parameters | One query parameter for each option | One `input_json` parameter with a JSON object |
| Response | `success` and `reviews` at the top | A `response` object with `reviews` |

A nonzero `StartOffset` without a cursor now throws `NotSupportedException`.

### Different results

| Call | 2.0.0 | 2.1.0 |
| --- | --- | --- |
| A text that looks like a date, in news, reviews and featured items | Changed to another date format | The text from Steam |
| An empty response for news, reviews or featured items | `JsonReaderException` | `SteamApiBadRequestException`, as for all other calls |
| `JsonConvert.DefaultSettings` of your application | Changed how the client reads responses | No effect on responses. `FromJson` methods still use them |
| An age such as `17+`, or a vote or comment count of a review above `int.MaxValue` | The call failed | The age is 17. The count is zero |
| A status of 500 or higher with a body that breaks off | The call failed at once | The client repeats the request |
| The time limit | One limit for the headers and the body, except for the catalog | [One limit for each](SteamWebApiLib%20-%20Client%20Settings.md#limit-the-time) |
| `GetHashCode` of an app or a featured item | The same number in each run | Another number in each run. Do not save hash codes |
| `ToString` of a model without a name | Null | An empty text |
| `SteamAppBriefInfo.ToString` | The name of the class | The name of the app |
| `Platforms.ToString` | Commas for missing platforms, such as `Windows,,` | Only the supported platforms |
| `ReleaseDate.ToString` without a date text | `Coming Soon` for each app | `Coming Soon` only for an upcoming app, else an empty text |
| `JsonConvert.SerializeObject` for an app with controller support or an item with a discount date | `NotImplementedException` | The JSON of the object |
| `JsonConvert.SerializeObject` for other models | | The JSON also has the new properties |

### Requests of the default client

- The client accepts compressed responses. A client from `CreateWithHandlers` keeps the setting of its handlers.
- The default client reuses a connection for 15 minutes at most. You can [change this limit](SteamWebApiLib%20-%20Client%20Settings.md#limit-the-age-of-a-connection). The client now uses `SocketsHttpHandler`, which can ignore the proxy settings of an Android device. See [how to supply a transport](SteamWebApiLib%20-%20Client%20Settings.md#supply-a-test-transport).
- A catalog request asks for 50,000 apps. If your test transport compares whole addresses, add `max_results=50000`. For the old size, set `SteamApiConfig.CatalogPageSize` to 10,000.
- The first catalog load needs [more memory for a short time][study].

## From 1.1.0 to 2.0.0

Version 1.1.0 can no longer load the catalog or the reviews, because Steam retired both addresses. Update to 2.1.0 directly, because 2.0.0 repairs only the catalog. Then also read [From 2.0.0 to 2.1.0](#from-200-to-210).

1. Move your application to .NET 10. For .NET Standard 2.0, only [version 1.1.0][old] is available.
2. If you call `GetAppListAsync`, set a [Steam Web API key](SteamWebApiLib%20-%20Catalog.md#set-the-key).
   Keep the default `SteamPoweredBaseUrl`.
3. Handle the new warnings about null. Steam can leave out a price, a release date or a list.
   A [missing price](SteamWebApiLib%20-%20Store%20and%20Prices.md#read-a-price) is not a price of zero.
4. Remove any correction of prices. Version 1.1.0 read a price with the number format of the computer, so 14.25 could become 1,425. Now the format has no effect.
5. If you compare store addresses in tests, expect `https` in place of `http`.

[releases]: https://github.com/Vasar007/SteamWebApiLib/releases
[old]: https://www.nuget.org/packages/SteamWebApiLib/1.1.0
[study]: https://github.com/Vasar007/SteamWebApiLib/wiki/Performance-Responses-and-Catalog-Pages#first-catalog-load
