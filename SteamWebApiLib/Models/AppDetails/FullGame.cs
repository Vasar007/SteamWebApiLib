using Newtonsoft.Json;

namespace SteamWebApiLib.Models.AppDetails;

/// <summary>
/// The game that a DLC, a demo or a soundtrack belongs to.
/// </summary>
public sealed class FullGame
{
    /// <summary>
    /// The Steam app ID of the game.
    /// </summary>
    [JsonProperty("appid")]
    public int AppId { get; set; }

    /// <summary>
    /// The display name of the game.
    /// </summary>
    [JsonProperty("name")]
    public string? Name { get; set; }


    /// <summary>
    /// Creates a new instance of <see cref="FullGame"/>.
    /// </summary>
    public FullGame()
    {
    }

    #region Object Overridden Methods

    /// <inheritdoc/>
    public override string ToString() => Name ?? string.Empty;

    #endregion
}
