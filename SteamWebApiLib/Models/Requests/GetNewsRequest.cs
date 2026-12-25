using System;

namespace SteamWebApiLib.Models.Requests
{
    /// <summary>
    /// Options for reading an app's news feed.
    /// Steam documents these options in <see href="https://partner.steamgames.com/doc/webapi/ISteamNews#GetNewsForApp">GetNewsForApp</see>.
    /// </summary>
    public class GetNewsRequest
    {
        /// <summary>
        /// The Steam app ID.
        /// </summary>
        public int AppId { get; set; }

        /// <summary>
        /// The maximum length of each news item.
        /// </summary>
        public int? MaxLength { get; set; }

        /// <summary>
        /// The time limit for older news items.
        /// </summary>
        public DateTimeOffset? EndDate { get; set; }

        /// <summary>
        /// The requested number of news items.
        /// </summary>
        public int? Count { get; set; }


        /// <summary>
        /// Requests news for the specified app ID.
        /// </summary>
        public GetNewsRequest(int appId)
        {
            AppId = appId;
        }
    }
}
