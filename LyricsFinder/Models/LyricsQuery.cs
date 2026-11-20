using MusicWaffle.Plugins.Models;

namespace MusicWaffle.OfficialPlugins.LyricsFinder.Models;

/// <summary>
/// What a provider needs to find the lyrics of one track
/// </summary>
internal sealed class LyricsQuery
{
    public required string Title { get; init; }
    public required string Artist { get; init; }
    public string Album { get; init; } = string.Empty;
    
    /// <summary>
    /// Seconds, 0 = not known
    /// </summary>
    public double Duration { get; init; }
    
    /// <summary>
    /// Null when the track has no title or no artist: there is nothing to look for
    /// </summary>
    public static LyricsQuery? From(TrackInfo track)
    {
        var artist = string.IsNullOrWhiteSpace(track.Artist) ? track.AlbumArtist : track.Artist;
        if (string.IsNullOrWhiteSpace(track.Title) || string.IsNullOrWhiteSpace(artist))
        {
            return null;
        }
        
        return new LyricsQuery
        {
            Title = track.Title.Trim(),
            Artist = artist.Trim(),
            Album = track.Album.Trim(),
            Duration = track.Duration
        };
    }
    
    /// <summary>
    /// The same track gives the same key
    /// </summary>
    public string GetKey()
    {
        return $"{Artist}\n{Title}\n{Album}\n{(int)Math.Round(Duration)}".ToLowerInvariant();
    }
}
