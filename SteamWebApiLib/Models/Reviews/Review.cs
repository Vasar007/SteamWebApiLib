using System;
using Newtonsoft.Json;

namespace SteamWebApiLib.Models.Reviews
{
    /// <summary>
    /// One user review and its votes.
    /// </summary>
    public class Review
    {
        /// <summary>
        /// The Steam review ID.
        /// </summary>
        [JsonProperty("recommendationid")]
        public int RecommendationId { get; set; }

        /// <summary>
        /// The profile of the reviewer.
        /// </summary>
        [JsonProperty("author")]
        public ReviewAuthor? Author { get; set; }

        [JsonProperty("language")]
        internal string? LanguageInternal { get; set; }

        /// <summary>
        /// The review language, or Unknown for an unrecognized value.
        /// </summary>
        public Language Language =>
            Enum.TryParse<Language>(LanguageInternal, true, out var language)
            ? language
            : Language.Unknown;

        /// <summary>
        /// The review text.
        /// </summary>
        [JsonProperty("review")]
        public string? Comment { get; set; }

        [JsonProperty("timestamp_created")]
        internal int CreatedInternal { get; set; }

        /// <summary>
        /// The original publication time in UTC.
        /// </summary>
        public DateTimeOffset Created => DateTimeOffset.FromUnixTimeSeconds(CreatedInternal);

        [JsonProperty("timestamp_updated")]
        internal int UpdatedInternal { get; set; }

        /// <summary>
        /// The time of the last edit in UTC.
        /// </summary>
        public DateTimeOffset Updated => DateTimeOffset.FromUnixTimeSeconds(UpdatedInternal);

        /// <summary>
        /// Whether the author recommends the app.
        /// </summary>
        [JsonProperty("voted_up")]
        public bool VotedUp { get; set; }

        /// <summary>
        /// The number of helpful votes.
        /// </summary>
        [JsonProperty("votes_up")]
        public int VotesUp { get; set; }

        /// <summary>
        /// The number of funny votes.
        /// </summary>
        [JsonProperty("votes_funny")]
        public int VotesFunny { get; set; }

        /// <summary>
        /// The vote score that Steam assigns to the review.
        /// </summary>
        [JsonProperty("weighted_vote_score")]
        public float WeightedVoteScore { get; set; }

        /// <summary>
        /// The number of comments on the review.
        /// </summary>
        [JsonProperty("comment_count")]
        public int CommentCount { get; set; }

        /// <summary>
        /// Whether the reviewer bought the app on Steam.
        /// </summary>
        [JsonProperty("steam_purchase")]
        public bool SteamPurchase { get; set; }

        /// <summary>
        /// Whether the reviewer received the app for free.
        /// </summary>
        [JsonProperty("received_for_free")]
        public bool ReceivedForFree { get; set; }

        /// <summary>
        /// Whether the author wrote the review during early access.
        /// </summary>
        [JsonProperty("written_during_early_access")]
        public bool WrittenDuringEarlyAccess { get; set; }


        /// <summary>
        /// Creates a new instance of <see cref="Review"/>.
        /// </summary>
        public Review()
        {
        }
    }
}
