using System;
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

    [JsonProperty("url")]
    internal string? UrlInternal { get; set; }

    /// <summary>
    /// The address of the page with the reviews, or null if Steam sent no valid address.
    /// </summary>
    [JsonIgnore]
    public Uri? Url
    {
        get => WebLink.Parse(UrlInternal);
        set => UrlInternal = value?.OriginalString;
    }


    /// <summary>
    /// Creates a new instance of <see cref="Metacritic"/>.
    /// </summary>
    public Metacritic()
    {
    }
}
