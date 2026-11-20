using System.Text.Json.Serialization;
using MusicWaffle.OfficialPlugins.LyricsFinder.Services;

namespace MusicWaffle.OfficialPlugins.LyricsFinder.Models;

/// <summary>
/// A source of lyrics as it is written in a provider file ("Providers/*.json"). The names in the file are not case sensitive,
/// comments and trailing commas are allowed, a name this class does not have is an error
/// </summary>
internal sealed class ProviderConfig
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
    /// Sent with every request of the source ("User-Agent" replaces the default one)
    /// </summary>
    public Dictionary<string, string> Headers { get; init; } = [];
    
    /// <summary>
    /// Values for the web addresses, made from the track: "artist", "title", "album", "duration" (seconds, empty when not known)
    /// and "query" ("artist - title") exist without being listed here. A variable listed here replaces the one of the same name
    /// </summary>
    public Dictionary<string, VariableConfig> Variables { get; init; } = [];
    
    /// <summary>
    /// A search that finds the song first (for sources that need an id or an address of the song). Its "take" values
    /// become variables for the requests. Written as one search or as a list of searches: they are tried in order, the first
    /// one that finds the song wins (the first asks for "artist - title", the next ones for other forms of the same).
    /// Every search takes the same values. Nothing found by any = the source has no lyrics for the track
    /// </summary>
    [JsonPropertyName("lookup")]
    [JsonConverter(typeof(SingleOrListConverter<RequestConfig>))]
    public List<RequestConfig> Lookups { get; init; } = [];
    
    /// <summary>
    /// The requests that give the lyrics. They are tried in order, the first one that gives lyrics wins
    /// </summary>
    public List<RequestConfig> Requests { get; init; } = [];
}
