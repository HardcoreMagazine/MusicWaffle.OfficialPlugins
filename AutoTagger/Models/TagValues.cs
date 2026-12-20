namespace MusicWaffle.OfficialPlugins.AutoTagger.Models;

/// <summary>
/// The tags a file name or a web source gave for a track. A value that is null was not given: that tag stays as it is
/// </summary>
internal sealed class TagValues
{
    /// <summary>
    /// The tags a provider file can fill, as it names them in "fields" (the file name gives the title and the artist too)
    /// </summary>
    public static readonly IReadOnlyList<string> FieldNames =
    [
        "album",
        "albumArtist",
        "publisher",
        "genre",
        "number",
        "numberOfTotal",
        "year"
    ];
    
    public bool IsEmpty
    {
        get
        {
            return Title == null 
                   && Artist == null 
                   && Album == null 
                   && AlbumArtist == null 
                   && Publisher == null
                   && Genre == null 
                   && Number == null 
                   && NumberOfTotal == null 
                   && Year == null;
        }
    }
    
    public string? Title { get; init; }
    public string? Artist { get; init; }
    public string? Album { get; init; }
    public string? AlbumArtist { get; init; }
    public string? Publisher { get; init; }
    public string? Genre { get; init; }
    
    /// <summary>
    /// A whole number as text: "7"
    /// </summary>
    public string? Number { get; init; }
    public string? NumberOfTotal { get; init; }
    public string? Year { get; init; }
    
    /// <summary>
    /// The values of a provider file: maps the names of "FieldNames" (not case sensitive) to the text of the tag
    /// </summary>
    public static TagValues FromFields(IReadOnlyDictionary<string, string> fields)
    {
        var values = new Dictionary<string, string>(fields, StringComparer.OrdinalIgnoreCase);
        return new TagValues
        {
            Album = values.GetValueOrDefault("album"),
            AlbumArtist = values.GetValueOrDefault("albumArtist"),
            Publisher = values.GetValueOrDefault("publisher"),
            Genre = values.GetValueOrDefault("genre"),
            Number = values.GetValueOrDefault("number"),
            NumberOfTotal = values.GetValueOrDefault("numberOfTotal"),
            Year = values.GetValueOrDefault("year")
        };
    }
    
    /// <summary>
    /// These values, and what "other" has for the tags these do not give
    /// </summary>
    public TagValues Merge(TagValues? other)
    {
        if (other == null)
        {
            return this;
        }
        else
        {
            return new TagValues
            {
                Title = Title ?? other.Title,
                Artist = Artist ?? other.Artist,
                Album = Album ?? other.Album,
                AlbumArtist = AlbumArtist ?? other.AlbumArtist,
                Publisher = Publisher ?? other.Publisher,
                Genre = Genre ?? other.Genre,
                Number = Number ?? other.Number,
                NumberOfTotal = NumberOfTotal ?? other.NumberOfTotal,
                Year = Year ?? other.Year
            };
        }
    }
}
