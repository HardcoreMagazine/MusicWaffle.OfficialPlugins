namespace MusicWaffle.OfficialPlugins.LyricsFinder.Models;

/// <summary>
/// Lyrics a provider found. Only plain (unsynchronized) lyrics are kept: the timing of synced lyrics is often wrong, so the
/// plugin never writes it. Synced lyrics of a provider are turned into plain text (the timestamps are cut off)
/// </summary>
internal sealed class LyricsResult
{
    /// <summary>
    /// Name of the provider
    /// </summary>
    public required string Source { get; init; }
    
    /// <summary>
    /// The lyrics, line by line, without timestamps
    /// </summary>
    public required string Plain { get; init; }
}
