using System;
using Newtonsoft.Json;

namespace SteamWebApiLib.Models.Reviews
{
    /// <summary>
    /// Public profile and play time data for a reviewer.
    /// </summary>
    public class ReviewAuthor
    {
        /// <summary>
        /// The reviewer's Steam ID.
        /// </summary>
        [JsonProperty("steamid")]
        public ulong SteamId { get; set; }

        /// <summary>
        /// The number of games that the reviewer owns.
        /// </summary>
        [Obsolete("Steam no longer sends this number, so the value is always zero. There is no replacement. The next major version removes this property.")]
        [JsonProperty("num_games_owned")]
        public int NumGamesOwned { get; set; }

        /// <summary>
        /// The number of reviews by this author.
        /// </summary>
        [JsonProperty("num_reviews")]
        public int NumReviews { get; set; }

        [JsonProperty("playtime_forever")]
        internal int PlaytimeForeverInternal { get; set; }

        /// <summary>
        /// Total time that the reviewer played the app.
        /// </summary>
        public TimeSpan PlayTimeForever => TimeSpan.FromMinutes(PlaytimeForeverInternal);

        [JsonProperty("playtime_last_two_weeks")]
        internal int PlayTimeLastTwoWeeksInternal { get; set; }

        /// <summary>
        /// Time that the reviewer played the app in the last two weeks.
        /// </summary>
        public TimeSpan PlayTimeLastTwoWeeks => TimeSpan.FromMinutes(PlayTimeLastTwoWeeksInternal);

        [JsonProperty("playtime_at_review")]
        internal long PlayTimeAtReviewInternal { get; set; }

        /// <summary>
        /// Time that the reviewer had played the app when they wrote the review.
        /// </summary>
        public TimeSpan PlayTimeAtReview => TimeSpan.FromMinutes(PlayTimeAtReviewInternal);

        [JsonProperty("deck_playtime_at_review")]
        internal long DeckPlayTimeAtReviewInternal { get; set; }

        /// <summary>
        /// The part of <see cref="PlayTimeAtReview"/> on Steam Deck.
        /// </summary>
        public TimeSpan DeckPlayTimeAtReview => TimeSpan.FromMinutes(DeckPlayTimeAtReviewInternal);

        [JsonProperty("last_played")]
        internal int LastPlayedInternal { get; set; }

        /// <summary>
        /// The last time that the reviewer played the app, in UTC.
        /// </summary>
        public DateTimeOffset LastPlayed => DateTimeOffset.FromUnixTimeSeconds(LastPlayedInternal);


        /// <summary>
        /// Creates a new instance of <see cref="ReviewAuthor"/>.
        /// </summary>
        public ReviewAuthor()
        {
        }
    }
}
