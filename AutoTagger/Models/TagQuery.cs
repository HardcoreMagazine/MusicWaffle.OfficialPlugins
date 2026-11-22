using MusicWaffle.Plugins.Models;

namespace MusicWaffle.OfficialPlugins.AutoTagger.Models;

/// <summary>
/// What a provider needs to find the tags of one track
/// </summary>
internal sealed class TagQuery
{
    public required string Title { get; init; }
    public required string Artist { get; init; }
    public string Album { get; init; } = string.Empty;
    
    /// <summary>
    /// Seconds, 0 = not known
    /// </summary>
    public double Duration { get; init; }
    
    /// <summary>
    /// The title and the artist as the file name gave them, else as the tags of the track have them. Null when the track
    /// has no title or no artist either way: there is nothing to look for
    /// </summary>
    public static TagQuery? From(TrackInfo track, TagValues named)
    {
        var title = FirstText(named.Title, track.Title);
        var artist = FirstText(named.Artist, named.AlbumArtist, track.Artist, track.AlbumArtist);
        if (title.Length == 0 || artist.Length == 0)
        {
            return null;
        }
        
        return new TagQuery
        {
            Title = title,
            Artist = artist,
            Album = FirstText(named.Album, track.Album),
            Duration = track.Duration
        };
    }
    
    private static string FirstText(params string?[] texts)
    {
        return texts.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))?.Trim() ?? string.Empty;
    }
}
