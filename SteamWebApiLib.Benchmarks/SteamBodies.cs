using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace SteamWebApiLib.Benchmarks;

/// <summary>
/// Generated responses with the fields and sizes of real Steam responses.
/// </summary>
internal sealed class SteamBodies
{
    public const int AppId = 42;
    public const int FeaturedItems = 30;
    public const int NewsItems = 20;
    public const int Reviews = 100;
    public const int CatalogApps = 200_000;

    private const int CatalogPage = 50_000;

    private readonly Dictionary<string, byte[]> _bodies = new()
    {
        ["/api/appdetails"] = ToBytes(CreateApp()),
        ["/api/featuredcategories"] = ToBytes(CreateCategories()),
        ["/ISteamNews/GetNewsForApp/v0002/"] = ToBytes(CreateNews()),
        ["/IUserReviewsService/GetAppReviews/v1/"] = ToBytes(CreateReviews()),
    };
    private readonly Dictionary<int, byte[]> _catalog = Enumerable.Range(0, CatalogApps / CatalogPage)
        .ToDictionary(page => page * CatalogPage, page => ToBytes(CreateCatalogPage(page * CatalogPage)));

    public SteamBodies()
    {
    }

    public byte[] Find(Uri address)
    {
        if (address.AbsolutePath != "/IStoreService/GetAppList/v1/") return _bodies[address.AbsolutePath];

        const string cursor = "&last_appid=";
        var start = address.Query.IndexOf(cursor, StringComparison.Ordinal);
        return _catalog[start < 0 ? 0 : int.Parse(address.Query.AsSpan(start + cursor.Length), CultureInfo.InvariantCulture)];
    }

    private static byte[] ToBytes(object body)
    {
        return JsonSerializer.SerializeToUtf8Bytes(body);
    }

    private static string CreateText(int length)
    {
        const string sentence = "The island has a harbor, two villages and a <strong>long</strong> road. ";
        return new StringBuilder().Insert(0, sentence, length / sentence.Length + 1).ToString(0, length);
    }

    private static object CreateApp()
    {
        var data = new
        {
            type = "game",
            name = "Generated app",
            steam_appid = AppId,
            required_age = "18",
            is_free = false,
            detailed_description = CreateText(4000),
            about_the_game = CreateText(4000),
            short_description = CreateText(300),
            supported_languages = CreateText(300),
            pc_requirements = new { minimum = CreateText(600), recommended = CreateText(600) },
            mac_requirements = Array.Empty<object>(),
            developers = new[] { "Studio" },
            publishers = new[] { "Publisher" },
            price_overview = new { currency = "EUR", initial = 4999, final = 1999, discount_percent = 60 },
            platforms = new { windows = true, mac = false, linux = false },
            categories = Enumerable.Range(1, 20).Select(id => new { id, description = "Category" }),
            genres = Enumerable.Range(1, 3).Select(id => new { id = id.ToString(CultureInfo.InvariantCulture), description = "Genre" }),
            screenshots = Enumerable.Range(0, 20).Select(id => new { id, path_thumbnail = CreateText(150), path_full = CreateText(150) }),
            release_date = new { coming_soon = false, date = "21 Apr, 2016" },
        };
        return new Dictionary<string, object> { ["42"] = new { success = true, data } };
    }

    private static object CreateCategories()
    {
        var items = Enumerable.Range(1, FeaturedItems).Select(id => new
        {
            id,
            type = 0,
            name = "Featured app",
            discounted = true,
            discount_percent = 50,
            original_price = 1999,
            final_price = 999,
            currency = "EUR",
            large_capsule_image = CreateText(150),
            header_image = CreateText(150),
            windows_available = true,
            discount_expiration = 1700000000,
            controller_support = "full",
        });
        return new
        {
            specials = new { id = "cat_specials", name = "Specials", items },
            top_sellers = new { id = "cat_topsellers", name = "Top Sellers", items },
            new_releases = new { id = "cat_newreleases", name = "New Releases", items },
            status = 1,
        };
    }

    private static object CreateNews()
    {
        var newsitems = Enumerable.Range(1, NewsItems).Select(id => new
        {
            gid = id.ToString(CultureInfo.InvariantCulture),
            title = "Update",
            url = CreateText(100),
            is_external_url = true,
            author = "author",
            contents = CreateText(1500),
            feedlabel = "Announcements",
            date = 1700000000,
            feedname = "announcements",
            feed_type = 1,
            appid = AppId,
        });
        return new { appnews = new { appid = AppId, newsitems, count = NewsItems } };
    }

    private static object CreateReviews()
    {
        var reviews = Enumerable.Range(1, Reviews).Select(id => new
        {
            recommendationid = id.ToString(CultureInfo.InvariantCulture),
            author = new { steamid = "76561198000012345", num_reviews = 3, playtime_forever = 600, playtime_at_review = 500, last_played = 1700000000 },
            language = "english",
            review = CreateText(300),
            timestamp_created = 1700000000,
            timestamp_updated = 1700000000,
            voted_up = true,
            votes_up = 5,
            votes_funny = 1,
            weighted_vote_score = 0.52,
            comment_count = 0,
            steam_purchase = true,
        });
        return new { response = new { query_summary = new { num_reviews = Reviews }, reviews, cursor = "next" } };
    }

    private static object CreateCatalogPage(int lastId)
    {
        var apps = Enumerable.Range(lastId + 1, CatalogPage).Select(appid => new
        {
            appid,
            name = "Game number " + appid.ToString(CultureInfo.InvariantCulture),
            last_modified = 1700000000,
            price_change_number = 20000000,
        });
        var next = lastId + CatalogPage;
        return next < CatalogApps
            ? new { response = new { apps, have_more_results = true, last_appid = next } }
            : new { response = new { apps } };
    }
}
