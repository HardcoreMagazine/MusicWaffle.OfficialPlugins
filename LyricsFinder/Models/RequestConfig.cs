using System.Text.Json;

namespace MusicWaffle.OfficialPlugins.LyricsFinder.Models;

/// <summary>
/// One web request of a source. For "json" the answer is a JSON document and paths ("a.b.0.c", "*" = every element
/// of a list) lead to the values; for "html" the "extract" list says where the lyrics are in the page
/// </summary>
internal sealed class RequestConfig
{
    /// <summary>
    /// "{artist}", "{title}", "{album}", "{duration}", "{query}" and the variables of the file stand for the values (encoded for a web address),
    /// "{name|raw}" is not encoded. A "name=value" pair of the query whose variable is empty is left out
    /// </summary>
    public string Url { get; init; } = string.Empty;
    
    /// <summary>
    /// "json" or "html"
    /// </summary>
    public string Format { get; init; } = "json";
    
    /// <summary>
    /// Added to the headers of the source for this request
    /// </summary>
    public Dictionary<string, string> Headers { get; init; } = [];
    
    /// <summary>
    /// Json: the path of the list of results (the answer itself when the path is empty). Without it the answer is the one result
    /// </summary>
    public string? Candidates { get; init; }
    
    /// <summary>
    /// Json: the path inside a result to the data of the song (the result itself when it is not set)
    /// </summary>
    public string? Item { get; init; }
    
    /// <summary>
    /// Json: how to choose from the results. Without it the first result that passes "require" and "skip" is taken
    /// </summary>
    public MatchConfig? Match { get; init; }
    
    /// <summary>
    /// Json: a result must pass every condition
    /// </summary>
    public List<ConditionConfig> Require { get; init; } = [];
    
    /// <summary>
    /// Json: the path of a flag; a result whose flag is true is not used (an instrumental track)
    /// </summary>
    public string? Skip { get; init; }
    
    /// <summary>
    /// Json: the path of the plain lyrics in the chosen result
    /// </summary>
    public string? Plain { get; init; }
    
    /// <summary>
    /// Json: the path of the synced lyrics (LRC text) in the chosen result. Used only when there is no plain text:
    /// the lyrics are kept without their timestamps
    /// </summary>
    public string? Synced { get; init; }
    
    /// <summary>
    /// Json, for a lookup: maps a variable name to the path of its value in the chosen result
    /// </summary>
    public Dictionary<string, string> Take { get; init; } = [];
    
    /// <summary>
    /// Html: where the lyrics are. The extractors are tried in order, the first one that finds lyrics wins
    /// </summary>
    public List<ExtractConfig> Extract { get; init; } = [];
    
    /// <summary>
    /// Applied to every text this request found, one after another (after the filters of the extractor)
    /// </summary>
    public List<JsonElement> Filters { get; init; } = [];
    
    /// <summary>
    /// A text has to pass these, otherwise it is not lyrics: ["contains", "text"], ["not contains", "text"], ["matches", "regex", "options"], ["not matches", "regex"]
    /// </summary>
    public List<JsonElement> Validations { get; init; } = [];
    
    /// <summary>
    /// A text with fewer characters is not lyrics (a page that says "not found")
    /// </summary>
    public int MinLength { get; init; }
}
