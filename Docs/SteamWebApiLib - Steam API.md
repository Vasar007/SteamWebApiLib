# Steam API for developers

This guide shows where Steam documents its services and how the code of the library uses that documentation.
It is for people and agents who change the library. The code has the details, such as limits, codes and addresses.

## Find the documentation

| Service | What it gives | Start here |
| --- | --- | --- |
| Store catalog | IDs and names of all apps | [IStoreService][catalog] |
| Reviews | Reviews of an app and their totals | [IUserReviewsService][reviews] |
| News | News items of an app | [ISteamNews][news] |
| Store website | App pages, packages, prices and featured items | No official documentation |

The first three services belong to the Steam Web API. For a new question, read these pages first:

- [Overview][overview]: servers, request format and versions of a method.
- [Keys][keys]: types of keys and how to send them.
- [Responses][responses]: the meaning of each HTTP status code.
- [Reference][reference]: all documented services. Look here for a service that the library does not use yet.

The [wiki][wiki] describes how the services behave: how to get a key, limits, caching and what we saw in live responses.

## Check a value

The link to the documentation stands beside the limit, code or address that it explains. Run this command from the root of the repository to list all of these links.

```sh
git grep -n "partner.steamgames.com" -- "*.cs"
```

1. Open the link beside the value and find the method or the enum with the same name.
2. Compare the value with the text of Steam. The description of a parameter gives its default and its limit.
3. If the value differs, correct the value.

## Research the store

Steam does not document the store addresses and can change them without notice.

1. Send the request yourself and save the complete response.
2. Repeat it for several apps, for example a free one, one with a discount, one that is not released and an ID that does not exist.
3. Compare the responses. A field that one response lacks is optional.
4. Write down what you saw as an observation with its date, not as a rule of Steam. Put it on the [wiki][wiki].

## Change the library

The Steam API client builds all requests. Start there and follow the links in the [library code][code].

Put a new link beside the value that it explains, and point it to the exact section.

Add a short local response to the [tests][tests] for each new case. The [build guide][build] shows how to check the library against live Steam.

[catalog]: https://partner.steamgames.com/doc/webapi/IStoreService
[reviews]: https://partner.steamgames.com/doc/webapi/IUserReviewsService
[news]: https://partner.steamgames.com/doc/webapi/ISteamNews
[overview]: https://partner.steamgames.com/doc/webapi_overview
[keys]: https://partner.steamgames.com/doc/webapi_overview/auth
[responses]: https://partner.steamgames.com/doc/webapi_overview/responses
[reference]: https://partner.steamgames.com/doc/webapi
[wiki]: https://github.com/Vasar007/SteamWebApiLib/wiki/Working-with-Steam
[code]: ../SteamWebApiLib
[build]: SteamWebApiLib%20-%20Build%20and%20Test.md
[tests]: ../SteamWebApiLib.Tests
