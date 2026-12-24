using System;
using System.Collections.Generic;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Models.Reviews;

namespace SteamWebApiLibTests.TestCases
{
    internal sealed class ReviewInputCases : List<Object[]>
    {
        private const Int32 AppId = 42;
        private const String DefaultInput = @"{""appid"":42,""filter"":0,""languages"":[""all""],""review_type"":0,""purchase_type"":1}";

        private static readonly Dictionary<String, (GetReviewsRequest Request, String Input)> Requests = new()
        {
            { "Defaults", (new GetReviewsRequest(AppId), DefaultInput) },
            { "Offset of the first page", (new GetReviewsRequest(AppId) { StartOffset = 0 }, DefaultInput) },
            {
                "Recent negative reviews from Steam buyers",
                (
                    new GetReviewsRequest(AppId)
                    {
                        Filter = ReviewFilter.Recent,
                        Language = "german",
                        ReviewType = ReviewType.Negative,
                        PurchaseType = ReviewPurchaseType.SteamPurchase,
                    },
                    @"{""appid"":42,""filter"":1,""languages"":[""german""],""review_type"":2,""purchase_type"":0}"
                )
            },
            {
                "Updated positive reviews from other buyers",
                (
                    new GetReviewsRequest(AppId)
                    {
                        Filter = ReviewFilter.Updated,
                        ReviewType = ReviewType.Positive,
                        PurchaseType = ReviewPurchaseType.NonSteamPurchase,
                    },
                    @"{""appid"":42,""filter"":2,""languages"":[""all""],""review_type"":1,""purchase_type"":2}"
                )
            },
            {
                "Day range and reserved characters without a cursor",
                (
                    new GetReviewsRequest(AppId) { DayRange = 14, Language = "english#a&b=\"1\"", Cursor = " " },
                    @"{""appid"":42,""filter"":0,""languages"":[""english#a&b=\""1\""""],""review_type"":0,""purchase_type"":1,""day_range"":14}"
                )
            },
            {
                "Reviews of all days",
                (
                    new GetReviewsRequest(AppId) { DayRange = 0 },
                    @"{""appid"":42,""filter"":0,""languages"":[""all""],""review_type"":0,""purchase_type"":1,""day_range"":0}"
                )
            },
            {
                "Large page of funny reviews with off-topic activity",
                (
                    new GetReviewsRequest(AppId) { Filter = ReviewFilter.Funny, ReviewsPerPage = 100, IncludeOffTopicActivity = true },
                    @"{""appid"":42,""filter"":3,""languages"":[""all""],""review_type"":0,""purchase_type"":1,""num_per_page"":100,""filter_offtopic_activity"":false}"
                )
            },
            {
                "Reviews between two dates",
                (
                    new GetReviewsRequest(AppId)
                    {
                        CreatedFrom = DateTimeOffset.FromUnixTimeSeconds(1700000000),
                        CreatedTo = DateTimeOffset.FromUnixTimeSeconds(1700086400),
                    },
                    @"{""appid"":42,""filter"":0,""languages"":[""all""],""review_type"":0,""purchase_type"":1,""date_range_start"":1700000000,""date_range_end"":1700086400}"
                )
            },
            {
                "Reviews between two fractions of a second",
                (
                    new GetReviewsRequest(AppId)
                    {
                        CreatedFrom = DateTimeOffset.FromUnixTimeMilliseconds(1700000000500),
                        CreatedTo = DateTimeOffset.FromUnixTimeMilliseconds(1700086400500),
                    },
                    @"{""appid"":42,""filter"":0,""languages"":[""all""],""review_type"":0,""purchase_type"":1,""date_range_start"":1700000001,""date_range_end"":1700086400}"
                )
            },
            {
                "Reviews since a date",
                (
                    new GetReviewsRequest(AppId) { CreatedFrom = DateTimeOffset.FromUnixTimeSeconds(1700000000) },
                    @"{""appid"":42,""filter"":0,""languages"":[""all""],""review_type"":0,""purchase_type"":1,""date_range_start"":1700000000,""date_range_end"":4294967295}"
                )
            },
            {
                "Reviews until a date",
                (
                    new GetReviewsRequest(AppId) { CreatedTo = DateTimeOffset.FromUnixTimeSeconds(1700086400) },
                    @"{""appid"":42,""filter"":0,""languages"":[""all""],""review_type"":0,""purchase_type"":1,""date_range_start"":1,""date_range_end"":1700086400}"
                )
            },
            {
                "Cursor replaces the offset, and a blank language is not sent",
                (
                    new GetReviewsRequest(AppId) { Cursor = "AoJ4+b/=&", StartOffset = 20, Language = "" },
                    @"{""appid"":42,""filter"":0,""review_type"":0,""purchase_type"":1,""cursor"":""AoJ4+b/=&""}"
                )
            },
        };

        public ReviewInputCases()
        {
            foreach (var name in Requests.Keys)
            {
                Add(new Object[] { name });
            }
        }

        public static GetReviewsRequest GetRequest(String name)
        {
            return Requests[name].Request;
        }

        public static String GetInput(String name)
        {
            return Requests[name].Input;
        }
    }
}
