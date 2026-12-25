# News

`GetAppNewsAsync` returns the news feed of an app and needs no key.

```csharp
using System;
using SteamWebApiLib;
using SteamWebApiLib.Models.Requests;

using var client = new SteamApiClient();
var news = await client.GetAppNewsAsync(new GetNewsRequest(440)
{
    Count = 5,
    MaxLength = 300,
});
foreach (var item in news.NewsItems ?? [])
{
    Console.WriteLine($"{item.Date:d} {item.Title}");
}
```

| Property of the request | Effect | Without it |
| --- | --- | --- |
| `Count` | The number of items | 20 items |
| `MaxLength` | Shortens the text of each item. Zero gives the full text | The full text |
| `EndDate` | Returns only items from before this time | The newest items |

`Contents` can hold markup from the author of the item. Encode it before you show it on a web page.

Since 2.1.0, `Tags` holds the labels of an item, such as `patchnotes`, or null.
Also since 2.1.0, `SteamAppNews.Count` is the number of all news items of the app, not only of the returned ones.

Steam describes the options in [ISteamNews](https://partner.steamgames.com/doc/webapi/ISteamNews).
