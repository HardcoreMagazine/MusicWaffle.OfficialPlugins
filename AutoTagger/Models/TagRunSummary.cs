namespace MusicWaffle.OfficialPlugins.AutoTagger.Models;

/// <summary>
/// What a run over the selected tracks did: shown to the user at the end
/// </summary>
internal sealed class TagRunSummary
{
    public int Total { get; init; }
    
    /// <summary>
    /// Tracks whose file was written
    /// </summary>
    public int Updated { get; set; }
    
    /// <summary>
    /// Tracks whose file name fits no template
    /// </summary>
    public int NoTemplate { get; set; }
    
    /// <summary>
    /// Tracks the web sources answered, but had nothing for
    /// </summary>
    public int WebMissed { get; set; }
    
    /// <summary>
    /// Tracks no web source answered for (no network, a refusal)
    /// </summary>
    public int WebFailed { get; set; }
    
    /// <summary>
    /// Tracks whose file could not be written
    /// </summary>
    public int Failed { get; set; }
}
