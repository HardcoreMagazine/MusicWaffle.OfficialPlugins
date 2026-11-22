using MusicWaffle.Plugins.Models;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Models;

/// <summary>
/// What a provider needs to find the cover of one track
/// </summary>
internal sealed class CoverQuery
{
    public const string SmallSize = "small";
    public const string LargeSize = "large";
    
    /// <summary>
    /// The artist of the track; the album artist when the track has none
    /// </summary>
    public required string Artist { get; init; }
    
    /// <summary>
    /// The artist of the album; the artist of the track when the album has none
    /// </summary>
    public required string AlbumArtist { get; init; }
    
    public string Album { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    
    /// <summary>
    /// Seconds, 0 = not known
    /// </summary>
    public double Duration { get; init; }
    
    /// <summary>
    /// "small" or "large": what the user chose. The source file says how big each is
    /// </summary>
    public string Size { get; init; } = LargeSize;
    
    /// <summary>
    /// Null when there is nothing to look for: no artist, or neither an album nor a title
    /// </summary>
    public static CoverQuery? From(TrackInfo track, string size)
    {
        return From(track.Artist, track.AlbumArtist, track.Album, track.Title, track.Duration, size);
    }
    
    /// <summary>
    /// The same, for texts that do not come from a library track (the editor shows what the user typed)
    /// </summary>
    public static CoverQuery? From(string artist, string albumArtist, string album, string title, double duration, string size)
    {
        var trackArtist = string.IsNullOrWhiteSpace(artist) ? albumArtist : artist;
        var coverArtist = string.IsNullOrWhiteSpace(albumArtist) ? artist : albumArtist;
        if (string.IsNullOrWhiteSpace(trackArtist) || (string.IsNullOrWhiteSpace(album) && string.IsNullOrWhiteSpace(title)))
        {
            return null;
        }
        
        return new CoverQuery
        {
            Artist = trackArtist.Trim(),
            AlbumArtist = coverArtist.Trim(),
            Album = album.Trim(),
            Title = title.Trim(),
            Duration = duration,
            Size = size
        };
    }
    
    /// <summary>
    /// The tracks of one album give the same key (the title and the length do not count when the album is known)
    /// </summary>
    public string GetKey()
    {
        var key = Album.Length > 0
            ? $"{AlbumArtist}\n{Album}\n{Size}"
            : $"{Artist}\n{Title}\n{(int)Math.Round(Duration)}\n{Size}";
        return key.ToLowerInvariant();
    }
}
