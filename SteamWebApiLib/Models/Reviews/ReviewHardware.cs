using Newtonsoft.Json;

namespace SteamWebApiLib.Models.Reviews;

/// <summary>
/// The computer that a reviewer chose to show with a review.
/// </summary>
public sealed class ReviewHardware
{
    /// <summary>
    /// The operating system.
    /// </summary>
    [JsonProperty("os")]
    public string? OperatingSystem { get; set; }

    /// <summary>
    /// The processor.
    /// </summary>
    [JsonProperty("cpu_name")]
    public string? Processor { get; set; }

    /// <summary>
    /// The graphics card.
    /// </summary>
    [JsonProperty("adapter_description")]
    public string? GraphicsCard { get; set; }

    /// <summary>
    /// System memory in megabytes.
    /// </summary>
    [JsonProperty("system_ram")]
    public long SystemMemory { get; set; }

    /// <summary>
    /// Video memory in megabytes.
    /// </summary>
    [JsonProperty("vram_size")]
    public long VideoMemory { get; set; }


    /// <summary>
    /// Creates a new instance of <see cref="ReviewHardware"/>.
    /// </summary>
    public ReviewHardware()
    {
    }
}
