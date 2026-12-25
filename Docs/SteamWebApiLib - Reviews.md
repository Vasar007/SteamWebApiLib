# Reviews

`GetReviewsAsync` returns one page of reviews and needs no key. It requires version 2.1.0.
Older versions call an address that Steam [retired][steam].

- [Read all reviews](#read-all-reviews)
- [Filter the reviews](#filter-the-reviews)
- [Read the totals](#read-the-totals)
- [Know the limits](#know-the-limits)

## Read all reviews

A cursor is a text that marks the position in the results. Pass the cursor of each page to the next request until the list is empty.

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
    CreatedFrom = DateTimeOffset.UtcNow.AddDays(-1),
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

The example prints the reviews of the last day. To read all reviews of the app, remove `CreatedFrom`. Steam leaves out off-topic reviews until you set `IncludeOffTopicActivity`.

Set the filter to `Recent` or `Updated` for such a loop.
With the default filter `All`, Steam sorts by helpfulness and always finds more reviews, so the loop does not end.

## Filter the reviews

| Property | Effect | Default |
| --- | --- | --- |
| `Filter` | The order: helpful, recently created, recently updated or funny | `All`, the helpful order |
| `ReviewsPerPage` | The size of a page, up to 100 | 20 reviews |
| `Language` | One [API language code][languages], such as `english` | `all` |
| `ReviewType` | Positive or negative reviews | Both |
| `PurchaseType` | Purchases on Steam or outside of Steam | Both |
| `CreatedFrom`, `CreatedTo` | The time when the author wrote the review. Both limits belong to the range | No limit |
| `DayRange` | How many days back Steam searches, up to 365. Zero means no limit | 30 days |
| `IncludeOffTopicActivity` | Adds the reviews that Steam marks as off-topic | `false` |

`DayRange` works only with the filter `All`. If Steam finds no review in that range, it can search more days.
`DayRangeUsed` in the response tells the range that Steam used.

`StartOffset` is obsolete, because Steam no longer supports it.
A request with a nonzero offset and no cursor throws `NotSupportedException`.

## Read the totals

`TotalMatching` is the number of reviews that match the request. `QuerySummary` has the score and the numbers of positive and negative reviews.
Steam sends the score and these numbers only with the first page and only for `ReviewType.All`. In other responses they are zero.

A [`Review`][review] has the text, the votes and the play time of the author.
`Hardware` and `DeveloperResponse` are null if Steam sends none.
A vote or comment count of zero can also mean a number that does not fit into `int`.

## Know the limits

- If you send too many requests, Steam answers with HTTP 429. The client does not repeat this request. See [errors](SteamWebApiLib%20-%20Client%20Settings.md#handle-errors).
- Steam can send the same answer for up to [10 minutes][caching], so a new review can appear later.
- For an unknown app, the call throws `SteamApiBadRequestException`. An app without reviews gives an empty list.

[review]: ../SteamWebApiLib/Models/Reviews/Review.cs
[languages]: https://partner.steamgames.com/doc/store/localization/languages
[steam]: https://github.com/Vasar007/SteamWebApiLib/wiki/Working-with-Steam#reviews
[caching]: https://github.com/Vasar007/SteamWebApiLib/wiki/Working-with-Steam#limits-and-caching
