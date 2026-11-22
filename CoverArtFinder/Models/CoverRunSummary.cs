namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Models;

/// <summary>
/// What a run over the selected tracks did: shown to the user at the end
/// </summary>
internal sealed class CoverRunSummary
{
    public int Total { get; init; }
    
    /// <summary>
    /// Tracks whose file got a new front cover
    /// </summary>
    public int Written { get; set; }
    
    /// <summary>
    /// Tracks that were left alone: they have a front cover (and the user did not ask to replace it), or the cover found is the one they have
    /// </summary>
    public int HasCover { get; set; }
    
    /// <summary>
    /// Tracks without an artist, or without an album and a title: nothing to look for
    /// </summary>
    public int NoQuery { get; set; }
    
    /// <summary>
    /// Tracks the sources answered, but had no cover for
    /// </summary>
    public int NotFound { get; set; }
    
    /// <summary>
    /// Tracks no source answered for (no network, a refusal)
    /// </summary>
    public int SourceFailed { get; set; }
    
    /// <summary>
    /// Tracks whose file could not be read or written
    /// </summary>
    public int Failed { get; set; }
}
