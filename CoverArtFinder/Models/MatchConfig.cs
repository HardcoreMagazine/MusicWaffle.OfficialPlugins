namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Models;

/// <summary>
/// How a result of a search is compared with the track. The paths lead to a text (or, with "*", to several: the artists of an album)
/// </summary>
internal sealed class MatchConfig
{
    /// <summary>
    /// Path of the title of the result. Without it the title is not compared
    /// </summary>
    public string? Title { get; init; }
    
    /// <summary>
    /// Path of the album title of the result (the result is an album). Without it the album is not compared
    /// </summary>
    public string? Album { get; init; }
    
    /// <summary>
    /// Path of the artist (or the artists) of the result. Without it the artist is not compared. The artist of the track and the
    /// artist of the album are both tried, the closer one counts
    /// </summary>
    public string? Artist { get; init; }
    
    /// <summary>
    /// Path of the length of the result in seconds. Without it the length is not compared
    /// </summary>
    public string? Duration { get; init; }
    
    /// <summary>
    /// The length of the result divided by this is seconds: 1000 when the source gives milliseconds
    /// </summary>
    public double DurationDivisor { get; init; } = 1;
    
    /// <summary>
    /// Seconds the length may differ (another master, silence at the end)
    /// </summary>
    public double DurationTolerance { get; init; } = 5;
    
    /// <summary>
    /// 0-1: how much the titles have to look alike (1 = the same after brackets, accents and punctuation are gone)
    /// </summary>
    public double MinTitle { get; init; } = 0.7;
    
    /// <summary>
    /// 0-1: the same for the album
    /// </summary>
    public double MinAlbum { get; init; } = 0.7;
    
    /// <summary>
    /// 0-1: the same for the artist (the best of the artists of the result counts)
    /// </summary>
    public double MinArtist { get; init; } = 0.7;
}
