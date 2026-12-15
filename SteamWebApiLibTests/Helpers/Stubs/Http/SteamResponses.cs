using System;
using System.Globalization;
using System.Linq;

namespace SteamWebApiLibTests.Helpers.Stubs.Http
{
    internal static class SteamResponses
    {
        public const String AppList = @"{
            ""metadata"": {},
            ""response"": { ""apps"": [
                { ""appid"": 10, ""name"": ""First game"" },
                { ""appid"": 20, ""name"": ""Second game"" }
            ] }
        }";

        public const String News = @"{
            ""appnews"": {
                ""appid"": $id,
                ""newsitems"": [{
                    ""appid"": $id, ""gid"": ""123"", ""title"": ""New map"",
                    ""url"": ""https://news.invalid/map"", ""author"": ""Studio"",
                    ""contents"": ""Explore the new map."", ""date"": 1600000000,
                    ""feedlabel"": ""Game updates"", ""feedname"": ""updates""
                }]
            }
        }";

        public const Int32 FeaturedAppsPerPlatform = 10;

        private const String FeaturedItem = @"{
            ""id"": $id, ""type"": 1, ""name"": ""Game $id"", ""currency"": ""USD"",
            ""discounted"": true, ""discount_percent"": 25, ""original_price"": 1900, ""final_price"": 1425,
            ""discount_expiration"": 1700000000, ""controller_support"": ""full"",
            ""header_image"": ""https://images.invalid/header.jpg"",
            ""large_capsule_image"": ""https://images.invalid/large.jpg"",
            ""small_capsule_image"": ""https://images.invalid/small.jpg""
        }";

        public static readonly String FeaturedApps = @"{
            ""status"": 1, ""layout"": ""default"", ""large_capsules"": [],
            ""featured_linux"": [" + FeaturedItems(100) + @"],
            ""featured_mac"": [" + FeaturedItems(200) + @"],
            ""featured_win"": [" + FeaturedItems(300) + @"]
        }";

        public static readonly String FeaturedCategories = @"{
            ""status"": 1,
            ""coming_soon"": { ""items"": [" + WithId(FeaturedItem, 101) + @"] },
            ""new_releases"": { ""items"": [" + WithId(FeaturedItem, 102) + @"] },
            ""specials"": { ""items"": [" + WithId(FeaturedItem, 103) + @"] },
            ""top_sellers"": { ""items"": [" + WithId(FeaturedItem, 104) + @"] },
            ""genres"": { ""name"": ""Genres"" },
            ""trailerslideshow"": { ""name"": ""Trailers"" }
        }";

        public const String Package = @"{
            ""$id"": { ""success"": true, ""data"": {
                ""name"": ""Starter pack"", ""purchase_text"": ""Buy the starter pack"",
                ""page_image"": ""https://images.invalid/page.jpg"",
                ""small_logo"": ""https://images.invalid/logo.jpg"",
                ""apps"": [{ ""id"": 322330, ""name"": ""Survival game"" }],
                ""price"": { ""currency"": ""USD"", ""initial"": 500, ""final"": 400, ""discount_percent"": 20 },
                ""platforms"": { ""windows"": true }, ""controller"": { ""full_gamepad"": true },
                ""release_date"": { ""coming_soon"": false, ""date"": ""21 Apr, 2016"" }
            } }
        }";

        public const String Reviews = @"{
            ""success"": 1, ""query_summary"": { ""num_reviews"": 1 },
            ""reviews"": [{
                ""recommendationid"": ""8123"", ""author"": {
                    ""steamid"": ""76561198000012345"", ""playtime_forever"": 183, ""playtime_last_two_weeks"": 47,
                    ""last_played"": 1609459207
                },
                ""timestamp_created"": 1609459260, ""timestamp_updated"": 1609545723,
                ""language"": ""english"", ""review"": ""I liked the new map."",
                ""voted_up"": true, ""votes_up"": 3, ""votes_funny"": 2, ""comment_count"": 1
            }]
        }";

        public const String AppDetails = @"{
            ""$id"": { ""success"": true, ""data"": {
                ""steam_appid"": $id, ""type"": ""game"", ""name"": ""Adventure $id"",
                ""required_age"": 12, ""supported_languages"": ""English, German"",
                ""price_overview"": { ""currency"": ""USD"", ""initial"": 1900, ""final"": 1425 },
                ""controller_support"": ""partial"", ""mac_requirements"": [],
                ""short_description"": ""An adventure"", ""about_the_game"": ""Explore an island."",
                ""detailed_description"": ""Find the treasure on the island."",
                ""developers"": [""Studio""], ""publishers"": [""Publisher""],
                ""website"": ""https://game.invalid"", ""support_info"": { ""url"": ""https://help.invalid"" },
                ""background"": ""https://images.invalid/background.jpg"",
                ""header_image"": ""https://images.invalid/header.jpg"",
                ""platforms"": { ""windows"": true }, ""pc_requirements"": { ""minimum"": ""4 GB RAM"" },
                ""categories"": [{ ""id"": 2, ""description"": ""Single-player"" }],
                ""genres"": [{ ""id"": ""25"", ""description"": ""Adventure"" }],
                ""dlc"": [600], ""packages"": [700], ""package_groups"": [{ ""name"": ""Standard"" }],
                ""achievements"": { ""total"": 8 }, ""recommendations"": { ""total"": 123 },
                ""release_date"": { ""coming_soon"": false, ""date"": ""10 Oct, 2010"" },
                ""movies"": [{ ""id"": 1, ""name"": ""Trailer"" }],
                ""screenshots"": [{ ""id"": 0, ""path_full"": ""https://images.invalid/island.jpg"" }]
            } }
        }";

        public static String WithId(String template, Int32 id)
        {
            return template.Replace("$id", id.ToString(CultureInfo.InvariantCulture));
        }

        private static String FeaturedItems(Int32 firstId)
        {
            var ids = Enumerable.Range(firstId, FeaturedAppsPerPlatform);
            return String.Join(",", ids.Select(id => WithId(FeaturedItem, id)));
        }
    }
}
