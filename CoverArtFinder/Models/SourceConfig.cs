namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Models;

/// <summary>
/// A web source of covers as it is written in a provider file ("Providers/*.json"). The names in the file are not case sensitive,
/// comments and trailing commas are allowed, a name this class does not have is an error
/// </summary>
internal sealed class SourceConfig
{
    /// <summary>
    /// Shown in the settings of the plugin
    /// </summary>
    public string Name { get; init; } = string.Empty;
    
    /// <summary>
    /// Shown under the name in the settings (optional)
    /// </summary>
    public string Description { get; init; } = string.Empty;
    
    /// <summary>
    /// Sources with a higher quality are asked first
    /// </summary>
    public int Quality { get; init; } = 50;
    
    /// <summary>
    /// False: the source is off until the user switches it on
    /// </summary>
    public bool Enabled { get; init; } = true;
    
    /// <summary>
    /// Milliseconds to leave between two searches of the source, whoever asks (0: no pause). A source that limits the requests
    /// (MusicBrainz: about one per second) answers with 503 when it is asked faster. The pictures are not kept apart by this
    /// </summary>
    public int RequestInterval { get; init; } = 0;
    
    /// <summary>
    /// Sent with every request of the source ("User-Agent" replaces the default one)
    /// </summary>
    public Dictionary<string, string> Headers { get; init; } = [];
    
    /// <summary>
    /// What "{size}" stands for in an address. Maps "small" and "large" (the two sizes the user can choose) to the text to put into the address ("500", "1200").
    /// Needed when an address uses "{size}"
    /// </summary>
    public Dictionary<string, string> Sizes { get; init; } = [];
    
    /// <summary>
    /// Values for the web addresses, made from the track: "artist", "albumartist", "title", "album", "duration" (seconds, empty when not known)
    /// and "query" ("albumartist - album", or "artist - title" when the track has no album). These exist without being listed here.
    /// A variable listed here replaces the one of the same name
    /// </summary>
    public Dictionary<string, VariableConfig> Variables { get; init; } = [];
    
    /// <summary>
    /// The requests that give the candidates. They are tried in order, the first one that gives candidates wins
    /// </summary>
    public List<RequestConfig> Requests { get; init; } = [];
}
