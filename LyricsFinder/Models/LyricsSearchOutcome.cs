namespace MusicWaffle.OfficialPlugins.LyricsLoader.Models;

/// <summary>
/// What a run over the sources brought: the lyrics (if any) and how the sources answered
/// </summary>
internal sealed class LyricsSearchOutcome
{
    /// <summary>
    /// The lyrics of the first source that had some, null when none of the asked sources had
    /// </summary>
    public LyricsResult? Result { get; init; }
    
    /// <summary>
    /// The place of the source that gave "Result" in the list of the sources, -1 without a result
    /// </summary>
    public int Index { get; init; } = -1;
    
    /// <summary>
    /// True when at least one source answered (a source that failed did not)
    /// </summary>
    public bool Answered { get; init; }
    
    /// <summary>
    /// The last failure of a source, null when no source failed
    /// </summary>
    public Exception? Failure { get; init; }
}
