namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Models;

/// <summary>
/// Where the user is in the pictures of one track: the source, its candidates, the next candidate to try and the picture shown last
/// </summary>
internal sealed class CoverCycle
{
    /// <summary>
    /// The place of the source in the list of sources; -1 = none was asked yet
    /// </summary>
    public int Provider { get; set; } = -1;
    
    public IReadOnlyList<CoverCandidate> Candidates { get; set; } = [];
    
    /// <summary>
    /// The place of the candidate the next call tries first
    /// </summary>
    public int Cursor { get; set; }
    
    /// <summary>
    /// Of the picture given last (see "CoverImage.GetHash"); empty = none
    /// </summary>
    public string LastHash { get; set; } = string.Empty;
    
    /// <summary>
    /// What a call changes is a copy: two calls for the same track never change the same object
    /// </summary>
    public CoverCycle Copy()
    {
        return new CoverCycle
        {
            Provider = Provider,
            Candidates = Candidates,
            Cursor = Cursor,
            LastHash = LastHash
        };
    }
}
