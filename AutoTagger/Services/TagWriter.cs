using System.Globalization;
using MusicWaffle.OfficialPlugins.AutoTagger.Models;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.AutoTagger.Services;

/// <summary>
/// Writes tags into the file of a track. A tag the file has already (the same text, the same number) is not written again, and a
/// track that would change in no tag is not written at all. Pictures and lyrics are never touched
/// </summary>
internal sealed class TagWriter
{
    private readonly IPluginTracks _tracks;
    
    public TagWriter(IPluginTracks tracks)
    {
        _tracks = tracks;
    }
    
    /// <summary>
    /// What has to change in the track so that it has the values; null when nothing does
    /// </summary>
    public static TrackChanges? CreateChanges(TrackInfo track, TagValues values)
    {
        var title = GetText(values.Title, track.Title);
        var artist = GetText(values.Artist, track.Artist);
        var album = GetText(values.Album, track.Album);
        var albumArtist = GetText(values.AlbumArtist, track.AlbumArtist);
        var publisher = GetText(values.Publisher, track.Publisher);
        var genre = GetText(values.Genre, track.Genre);
        var number = GetNumber(values.Number, track.Number);
        var numberOfTotal = GetNumber(values.NumberOfTotal, track.NumberOfTotal);
        var year = GetNumber(values.Year, track.Year);
        if (new[] { title, artist, album, albumArtist, publisher, genre, number, numberOfTotal, year }.All(x => x == null))
        {
            return null;
        }
        
        return new TrackChanges
        {
            Title = title,
            Artist = artist,
            Album = album,
            AlbumArtist = albumArtist,
            Publisher = publisher,
            Genre = genre,
            Number = number,
            NumberOfTotal = numberOfTotal,
            Year = year
        };
    }
    
    /// <summary>
    /// False when nothing was written because the file has the values already
    /// </summary>
    /// <exception cref="FileNotFoundException">The file does not exist or can not be written</exception>
    public async Task<bool> WriteAsync(TrackInfo track, TagValues values, CancellationToken cancellationToken)
    {
        var changes = CreateChanges(track, values);
        if (changes == null)
        {
            return false;
        }
        
        await _tracks.WriteAsync(track.Location, changes, cancellationToken).ConfigureAwait(false);
        return true;
    }
    
    /// <summary>
    /// The new text, or null when there is none or the track has it already
    /// </summary>
    private static string? GetText(string? value, string current)
    {
        return string.IsNullOrWhiteSpace(value) || string.Equals(value.Trim(), current.Trim(), StringComparison.Ordinal) ? null : value.Trim();
    }
    
    /// <summary>
    /// The same, for tags that hold a number: "07" and "7" are the same number
    /// </summary>
    private static string? GetNumber(string? value, string current)
    {
        if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number <= 0)
        {
            return null;
        }
        
        var isSame = int.TryParse(current, NumberStyles.None, CultureInfo.InvariantCulture, out var currentNumber) && currentNumber == number;
        return isSame ? null : number.ToString(CultureInfo.InvariantCulture);
    }
}
