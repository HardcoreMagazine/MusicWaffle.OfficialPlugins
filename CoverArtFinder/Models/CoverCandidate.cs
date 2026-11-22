namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Models;

/// <summary>
/// A place a source says a cover may be found: the addresses of its picture, the best first
/// </summary>
internal sealed class CoverCandidate
{
    /// <summary>
    /// The pictures of the candidate: the first one that exists is used
    /// </summary>
    public required IReadOnlyList<string> Urls { get; init; }
    
    /// <summary>
    /// What the source calls the album of the cover, for the log; empty when it does not say
    /// </summary>
    public string Label { get; init; } = string.Empty;
}
