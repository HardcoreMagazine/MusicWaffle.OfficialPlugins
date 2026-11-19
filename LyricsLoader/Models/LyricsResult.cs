namespace MusicWaffle.OfficialPlugins.LyricsLoader.Models;

/// <summary>
/// Lyrics a provider found. At least one of the texts is not null
/// </summary>
internal sealed class LyricsResult
{
    /// <summary>
    /// Name of the provider
    /// </summary>
    public required string Source { get; init; }
    
    /// <summary>
    /// Plain lyrics, null = the provider has none
    /// </summary>
    public string? Plain { get; init; }
    
    /// <summary>
    /// LRC text, "[mm:ss.xx] text" per line, null = the provider has none
    /// </summary>
    public string? Synced { get; init; }
}
