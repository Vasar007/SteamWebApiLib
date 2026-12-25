using Newtonsoft.Json;

namespace SteamWebApiLib.Models.AppDetails;

/// <summary>
/// The score of an app on Metacritic.
/// </summary>
public sealed class Metacritic
{
    /// <summary>
    /// The score from 0 to 100.
    /// </summary>
    [JsonProperty("score")]
    public int Score { get; set; }

    /// <summary>
    /// The address of the page with the reviews.
    /// </summary>
    [JsonProperty("url")]
    public string? Url { get; set; }


    /// <summary>
    /// Creates a new instance of <see cref="Metacritic"/>.
    /// </summary>
    public Metacritic()
    {
    }
}
