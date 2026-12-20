namespace MusicWaffle.OfficialPlugins.AutoTagger.Models;

/// <summary>
/// How to pick one release (a "variant") when a song is on several of them: that one gives the album, the track number and so on.
/// The best variant wins: first the one whose album looks like the album of the track, then the one that meets the most "prefer" conditions,
/// then the oldest, then the first
/// </summary>
internal sealed class VariantConfig
{
    /// <summary>
    /// The path of the list of variants inside the chosen result
    /// </summary>
    public string Path { get; init; } = string.Empty;
    
    /// <summary>
    /// The path of the album title inside a variant. Without it the album of the track is not compared
    /// </summary>
    public string? Album { get; init; }
    
    /// <summary>
    /// A variant must pass every condition
    /// </summary>
    public List<ConditionConfig> Require { get; init; } = [];
    
    /// <summary>
    /// A variant that passes more of these wins over one that passes fewer
    /// </summary>
    public List<ConditionConfig> Prefer { get; init; } = [];
    
    /// <summary>
    /// The path of a date text ("1975-11-21") inside a variant: of variants that are alike, the one with the smallest date
    /// wins (a variant without a date is the last)
    /// </summary>
    public string? Oldest { get; init; }
    
    /// <summary>
    /// Maps a tag name to the path of its value inside the chosen variant. A value found here replaces the one of "fields" of the request
    /// </summary>
    public Dictionary<string, string> Fields { get; init; } = [];
}
