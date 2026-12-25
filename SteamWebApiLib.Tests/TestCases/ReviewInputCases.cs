using System;
using System.Collections.Generic;
using SteamWebApiLib.Models.Requests;
using SteamWebApiLib.Models.Reviews;

namespace SteamWebApiLib.Tests.TestCases
{
    public sealed record ReviewInput(String Name, GetReviewsRequest Request, String Input) : NamedCase(Name);

    internal sealed class ReviewInputCases : TestCaseSource<ReviewInput>
    {
        private const Int32 AppId = 42;
        private const String DefaultInput = @"{""appid"":42,""filter"":0,""languages"":[""all""],""review_type"":0,""purchase_type"":1}";

        public ReviewInputCases()
        {
        }

        public override IEnumerable<ReviewInput> GetCases()
        {
            yield return new ReviewInput("Defaults", new GetReviewsRequest(AppId), DefaultInput);
#pragma warning disable CS0618 // The case covers the obsolete offset.
            yield return new ReviewInput("Offset of the first page", new GetReviewsRequest(AppId) { StartOffset = 0 }, DefaultInput);
#pragma warning restore CS0618
            yield return new ReviewInput(
                "Funny reviews",
                new GetReviewsRequest(AppId) { Filter = ReviewFilter.Funny },
                @"{""appid"":42,""filter"":3,""languages"":[""all""],""review_type"":0,""purchase_type"":1}"
            );
            yield return new ReviewInput(
                "Recent negative reviews from Steam buyers",
                new GetReviewsRequest(AppId)
                {
                    Filter = ReviewFilter.Recent,
                    Language = "german",
                    ReviewType = ReviewType.Negative,
                    PurchaseType = ReviewPurchaseType.SteamPurchase,
                },
                @"{""appid"":42,""filter"":1,""languages"":[""german""],""review_type"":2,""purchase_type"":0}"
            );
            yield return new ReviewInput(
                "Updated positive reviews from other buyers",
                new GetReviewsRequest(AppId)
                {
                    Filter = ReviewFilter.Updated,
                    ReviewType = ReviewType.Positive,
                    PurchaseType = ReviewPurchaseType.NonSteamPurchase,
                },
                @"{""appid"":42,""filter"":2,""languages"":[""all""],""review_type"":1,""purchase_type"":2}"
            );
            yield return new ReviewInput(
                "Day range and reserved characters without a cursor",
                new GetReviewsRequest(AppId) { DayRange = 14, Language = "english#a&b=\"1\"", Cursor = " " },
                @"{""appid"":42,""filter"":0,""languages"":[""english#a&b=\""1\""""],""review_type"":0,""purchase_type"":1,""day_range"":14}"
            );
            yield return new ReviewInput(
                "Reviews of all days",
                new GetReviewsRequest(AppId) { DayRange = 0 },
                @"{""appid"":42,""filter"":0,""languages"":[""all""],""review_type"":0,""purchase_type"":1,""day_range"":0}"
            );
            yield return new ReviewInput(
                "Large page with off-topic activity",
                new GetReviewsRequest(AppId) { ReviewsPerPage = 100, IncludeOffTopicActivity = true },
                @"{""appid"":42,""filter"":0,""languages"":[""all""],""review_type"":0,""purchase_type"":1,""num_per_page"":100,""filter_offtopic_activity"":false}"
            );
            yield return new ReviewInput(
                "Reviews between two dates",
                new GetReviewsRequest(AppId)
                {
                    CreatedFrom = DateTimeOffset.FromUnixTimeSeconds(1700000000),
                    CreatedTo = DateTimeOffset.FromUnixTimeSeconds(1700086400),
                },
                @"{""appid"":42,""filter"":0,""languages"":[""all""],""review_type"":0,""purchase_type"":1,""date_range_start"":1700000000,""date_range_end"":1700086400}"
            );
            yield return new ReviewInput(
                "Reviews between two fractions of a second",
                new GetReviewsRequest(AppId)
                {
                    CreatedFrom = DateTimeOffset.FromUnixTimeMilliseconds(1700000000500),
                    CreatedTo = DateTimeOffset.FromUnixTimeMilliseconds(1700086400500),
                },
                @"{""appid"":42,""filter"":0,""languages"":[""all""],""review_type"":0,""purchase_type"":1,""date_range_start"":1700000001,""date_range_end"":1700086400}"
            );
            yield return new ReviewInput(
                "Reviews since a date",
                new GetReviewsRequest(AppId) { CreatedFrom = DateTimeOffset.FromUnixTimeSeconds(1700000000) },
                @"{""appid"":42,""filter"":0,""languages"":[""all""],""review_type"":0,""purchase_type"":1,""date_range_start"":1700000000,""date_range_end"":4294967295}"
            );
            yield return new ReviewInput(
                "Reviews until a date",
                new GetReviewsRequest(AppId) { CreatedTo = DateTimeOffset.FromUnixTimeSeconds(1700086400) },
                @"{""appid"":42,""filter"":0,""languages"":[""all""],""review_type"":0,""purchase_type"":1,""date_range_start"":1,""date_range_end"":1700086400}"
            );
            yield return new ReviewInput(
                "Cursor replaces the offset, and a blank language is not sent",
#pragma warning disable CS0618 // The case covers the obsolete offset.
                new GetReviewsRequest(AppId) { Cursor = "AoJ4+b/=&", StartOffset = 20, Language = "" },
#pragma warning restore CS0618
                @"{""appid"":42,""filter"":0,""review_type"":0,""purchase_type"":1,""cursor"":""AoJ4+b/=&""}"
            );
        }
    }
}
