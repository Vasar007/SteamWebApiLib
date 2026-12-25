using Newtonsoft.Json;

namespace SteamWebApiLib.Models.AppDetails;

/// <summary>
/// The mature content that the store page declares.
/// </summary>
public sealed class ContentDescriptors
{
    /// <summary>
    /// The Steam IDs of the content types. The array is empty if the store declares none.
    /// </summary>
    [JsonProperty("ids")]
    public int[]? Ids { get; set; }

    /// <summary>
    /// The description from the developer.
    /// </summary>
    [JsonProperty("notes")]
    public string? Notes { get; set; }


    /// <summary>
    /// Creates a new instance of <see cref="ContentDescriptors"/>.
    /// </summary>
    public ContentDescriptors()
    {
    }
}
