using System.Text.Json;

namespace MusicWaffle.OfficialPlugins.AutoTagger.Models;

/// <summary>
/// One web request of a source. The answer is a JSON document; paths ("a.b.0.c", "*" = every element of a list) lead to the values
/// </summary>
internal sealed class RequestConfig
{
    /// <summary>
    /// "{artist}", "{title}", "{album}", "{duration}", "{query}" and the variables of the file stand for the values (encoded for a web address),
    /// "{name|raw}" is not encoded. A "name=value" pair of the query whose variable is empty is left out
    /// </summary>
    public string Url { get; init; } = string.Empty;
    
    /// <summary>
    /// Added to the headers of the source for this request
    /// </summary>
    public Dictionary<string, string> Headers { get; init; } = [];
    
    /// <summary>
    /// The path of the list of results (the answer itself when the path is empty). Without it the answer is the one result
    /// </summary>
    public string? Candidates { get; init; }
    
    /// <summary>
    /// The path inside a result to the data of the song (the result itself when it is not set)
    /// </summary>
    public string? Item { get; init; }
    
    /// <summary>
    /// How to choose from the results. Without it the first result that passes "require" and "skip" is taken
    /// </summary>
    public MatchConfig? Match { get; init; }
    
    /// <summary>
    /// A result must pass every condition
    /// </summary>
    public List<ConditionConfig> Require { get; init; } = [];
    
    /// <summary>
    /// The path of a flag; a result whose flag is true is not used (a video)
    /// </summary>
    public string? Skip { get; init; }
    
    /// <summary>
    /// Maps a tag name to the path of its value in the chosen result. The names: album, albumArtist, publisher, genre, number, numberOfTotal, year.
    /// A path that leads to several values (with "*") gives them joined with ", "
    /// </summary>
    public Dictionary<string, string> Fields { get; init; } = [];
    
    /// <summary>
    /// Maps a tag name to the changes of its text, applied one after another (a name, or a list with its arguments: ["replace", "a", "b"])
    /// </summary>
    public Dictionary<string, List<JsonElement>> Filters { get; init; } = [];
    
    /// <summary>
    /// For a song that is on several releases (an album, a single, a compilation): which one gives its tags
    /// </summary>
    public VariantConfig? Variants { get; init; }
}
