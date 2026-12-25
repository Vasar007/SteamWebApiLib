using System;
using System.Globalization;
using System.Linq;

namespace SteamWebApiLib.Tests.Helpers.Stubs.Http
{
    internal static class SteamResponses
    {
        public const Int32 FirstAppId = 10;
        public const String FirstAppName = "First game";
        public const Int32 SecondAppId = 20;
        public const String SecondAppName = "Second game";

        public static readonly String AppList = FormattableString.Invariant($@"{{
            ""metadata"": {{}},
            ""response"": {{ ""apps"": [
                {{ ""appid"": {FirstAppId}, ""name"": ""{FirstAppName}"" }},
                {{ ""appid"": {SecondAppId}, ""name"": ""{SecondAppName}"" }}
            ] }}
        }}");

        public const Int64 NewsId = 123;
        public const String NewsTitle = "New map";

        public static readonly String News = FormattableString.Invariant($@"{{
            ""appnews"": {{
                ""appid"": $id,
                ""newsitems"": [{{
                    ""appid"": $id, ""gid"": ""{NewsId}"", ""title"": ""{NewsTitle}"",
                    ""url"": ""https://news.invalid/map"", ""author"": ""Studio"",
                    ""contents"": ""Explore the new map."", ""date"": 1600000000,
                    ""feedlabel"": ""Game updates"", ""feedname"": ""updates""
                }}]
            }}
        }}");

        public const Int32 FeaturedAppsPerPlatform = 10;
        public const Int32 FeaturedAppType = 1;

        private static readonly String FeaturedItem = FormattableString.Invariant($@"{{
            ""id"": $id, ""type"": {FeaturedAppType}, ""name"": ""Game $id"", ""currency"": ""USD"",
            ""discounted"": true, ""discount_percent"": 25, ""original_price"": 1900, ""final_price"": 1425,
            ""discount_expiration"": 1700000000, ""controller_support"": ""full"",
            ""header_image"": ""https://images.invalid/header.jpg"",
            ""large_capsule_image"": ""https://images.invalid/large.jpg"",
            ""small_capsule_image"": ""https://images.invalid/small.jpg""
        }}");

        public const Int32 FirstLinuxAppId = 100;
        public const Int32 FirstMacAppId = 200;
        public const Int32 FirstWindowsAppId = 300;

        public static readonly String FeaturedApps = FormattableString.Invariant($@"{{
            ""status"": 1, ""layout"": ""default"", ""large_capsules"": [],
            ""featured_linux"": [{FeaturedItems(FirstLinuxAppId)}],
            ""featured_mac"": [{FeaturedItems(FirstMacAppId)}],
            ""featured_win"": [{FeaturedItems(FirstWindowsAppId)}]
        }}");

        public const Int32 ComingSoonAppId = 101;
        public const Int32 NewReleaseAppId = 102;
        public const Int32 SpecialAppId = 103;
        public const Int32 TopSellerAppId = 104;
        public const String GenresName = "Genres";
        public const String TrailersName = "Trailers";

        public static readonly String FeaturedCategories = FormattableString.Invariant($@"{{
            ""status"": 1,
            ""coming_soon"": {{ ""items"": [{WithId(FeaturedItem, ComingSoonAppId)}] }},
            ""new_releases"": {{ ""items"": [{WithId(FeaturedItem, NewReleaseAppId)}] }},
            ""specials"": {{ ""items"": [{WithId(FeaturedItem, SpecialAppId)}] }},
            ""top_sellers"": {{ ""items"": [{WithId(FeaturedItem, TopSellerAppId)}] }},
            ""genres"": {{ ""name"": ""{GenresName}"" }},
            ""trailerslideshow"": {{ ""name"": ""{TrailersName}"" }}
        }}");

        public const Int32 PackageAppId = 322330;
        public const String PackageAppName = "Survival game";

        public static readonly String Package = FormattableString.Invariant($@"{{
            ""$id"": {{ ""success"": true, ""data"": {{
                ""name"": ""Starter pack"", ""purchase_text"": ""Buy the starter pack"",
                ""page_image"": ""https://images.invalid/page.jpg"",
                ""small_logo"": ""https://images.invalid/logo.jpg"",
                ""apps"": [{{ ""id"": {PackageAppId}, ""name"": ""{PackageAppName}"" }}],
                ""price"": {{ ""currency"": ""USD"", ""initial"": 500, ""final"": 400, ""discount_percent"": 20 }},
                ""platforms"": {{ ""windows"": true }}, ""controller"": {{ ""full_gamepad"": true }},
                ""release_date"": {{ ""coming_soon"": false, ""date"": ""21 Apr, 2016"" }}
            }} }}
        }}");

        public const Int32 RecommendationId = 8123;
        public const UInt64 AuthorSteamId = 76561198000012345UL;
        public const Int32 VotesUp = 3;
        public const Int32 VotesFunny = 2;
        public const Int32 CommentCount = 1;
        public const Int32 CriticalReviewId = 8124;
        public const Int32 GiftReviewId = 8125;
        public const Int32 AuthorReviews = 13;
        public const Int32 ReviewScore = 8;
        public const String ReviewScoreDescription = "Very Positive";
        public const Int32 TotalPositive = 1154;
        public const Int32 TotalNegative = 112;
        public const Int32 TotalReviews = 1266;

        public static readonly String Reviews = FormattableString.Invariant($@"{{
            ""response"": {{
                ""query_summary"": {{
                    ""num_reviews"": 3, ""review_score"": {ReviewScore}, ""review_score_desc"": ""{ReviewScoreDescription}"",
                    ""total_positive"": {TotalPositive}, ""total_negative"": {TotalNegative}, ""total_reviews"": {TotalReviews}
                }},
                ""reviews"": [{{
                    ""recommendationid"": ""{RecommendationId}"", ""author"": {{
                        ""steamid"": ""{AuthorSteamId}"", ""playtime_forever"": 183, ""playtime_last_two_weeks"": 47,
                        ""last_played"": 1609459207
                    }},
                    ""timestamp_created"": 1609459260, ""timestamp_updated"": 1609545723,
                    ""language"": ""english"", ""review"": ""I liked the new map."", ""weighted_vote_score"": 0.5,
                    ""steam_purchase"": true, ""voted_up"": true, ""votes_up"": {VotesUp}, ""votes_funny"": {VotesFunny}, ""comment_count"": {CommentCount}
                }}, {{
                    ""recommendationid"": ""{CriticalReviewId}"", ""author"": {{ ""steamid"": ""{AuthorSteamId}"", ""num_reviews"": {AuthorReviews} }},
                    ""steam_purchase"": true, ""voted_up"": false, ""received_for_free"": false, ""written_during_early_access"": true
                }}, {{
                    ""recommendationid"": ""{GiftReviewId}"", ""steam_purchase"": false, ""voted_up"": true, ""received_for_free"": true
                }}]
            }}
        }}");

        public const String AppType = "game";
        public const Int32 RequiredAge = 12;
        public const String MinimumPcRequirements = "4 GB RAM";

        public static readonly String AppDetails = FormattableString.Invariant($@"{{
            ""$id"": {{ ""success"": true, ""data"": {{
                ""steam_appid"": $id, ""type"": ""{AppType}"", ""name"": ""Adventure $id"",
                ""required_age"": {RequiredAge}, ""supported_languages"": ""English, German"",
                ""price_overview"": {{ ""currency"": ""USD"", ""initial"": 1900, ""final"": 1425 }},
                ""controller_support"": ""partial"", ""mac_requirements"": [],
                ""short_description"": ""An adventure"", ""about_the_game"": ""Explore an island."",
                ""detailed_description"": ""Find the treasure on the island."",
                ""developers"": [""Studio""], ""publishers"": [""Publisher""],
                ""website"": ""https://game.invalid"", ""support_info"": {{ ""url"": ""https://help.invalid"" }},
                ""background"": ""https://images.invalid/background.jpg"",
                ""header_image"": ""https://images.invalid/header.jpg"",
                ""platforms"": {{ ""windows"": true }}, ""pc_requirements"": {{ ""minimum"": ""{MinimumPcRequirements}"" }},
                ""categories"": [{{ ""id"": 2, ""description"": ""Single-player"" }}],
                ""genres"": [{{ ""id"": ""25"", ""description"": ""Adventure"" }}],
                ""dlc"": [600], ""packages"": [700], ""package_groups"": [{{ ""name"": ""Standard"" }}],
                ""achievements"": {{ ""total"": 8 }}, ""recommendations"": {{ ""total"": 123 }},
                ""release_date"": {{ ""coming_soon"": false, ""date"": ""10 Oct, 2010"" }},
                ""movies"": [{{ ""id"": 1, ""name"": ""Trailer"" }}],
                ""screenshots"": [{{ ""id"": 0, ""path_full"": ""https://images.invalid/island.jpg"" }}]
            }} }}
        }}");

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
