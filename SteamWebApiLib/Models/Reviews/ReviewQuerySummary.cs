using Newtonsoft.Json;

namespace SteamWebApiLib.Models.Reviews;

/// <summary>
/// Review counts and score from the query response.
/// Steam documents these fields in <see href="https://partner.steamgames.com/doc/webapi/IUserReviewsService#GetAppReviews">GetAppReviews</see>.
/// </summary>
public class ReviewQuerySummary
{
    /// <summary>
    /// The number of reviews on this page.
    /// </summary>
    [JsonProperty("num_reviews")]
    public int NumReviews { get; set; }

    /// <summary>
    /// The numeric rating from Steam.
    /// It is zero if this is not the first page or the request does not use <see cref="ReviewType.All"/>.
    /// </summary>
    [JsonProperty("review_score")]
    public int ReviewScore { get; set; }

    /// <summary>
    /// The label for the review score.
    /// It is null if this is not the first page or the request does not use <see cref="ReviewType.All"/>.
    /// </summary>
    [JsonProperty("review_score_desc")]
    public string? ReviewScoreDescription { get; set; }

    /// <summary>
    /// The total number of positive reviews.
    /// It is zero if this is not the first page or the request does not use <see cref="ReviewType.All"/>.
    /// </summary>
    [JsonProperty("total_positive")]
    public int TotalPositive { get; set; }

    /// <summary>
    /// The total number of negative reviews.
    /// It is zero if this is not the first page or the request does not use <see cref="ReviewType.All"/>.
    /// </summary>
    [JsonProperty("total_negative")]
    public int TotalNegative { get; set; }

    /// <summary>
    /// The total number of reviews for the query.
    /// It is zero if this is not the first page or the request does not use <see cref="ReviewType.All"/>.
    /// </summary>
    [JsonProperty("total_reviews")]
    public int TotalReviews { get; set; }


    /// <summary>
    /// Creates a new instance of <see cref="ReviewQuerySummary"/>.
    /// </summary>
    public ReviewQuerySummary()
    {
    }
}
