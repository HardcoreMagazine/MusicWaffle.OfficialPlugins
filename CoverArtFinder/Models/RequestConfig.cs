using System.Text.Json;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Models;

/// <summary>
/// One web request of a source: it searches, and the pictures of what it finds are the candidates for the cover. The answer is a JSON
/// document; paths ("a.b.0.c", "*" = every element of a list) lead to the values
/// </summary>
internal sealed class RequestConfig
{
    /// <summary>
    /// "{artist}", "{albumartist}", "{title}", "{album}", "{duration}", "{query}" and the variables of the file stand for the values
    /// (encoded for a web address), "{name|raw}" is not encoded. A "name=value" pair of the query whose variable is empty is left out
    /// </summary>
    public string Url { get; init; } = string.Empty;
    
    /// <summary>
    /// Added to the headers of the source for this request
    /// </summary>
    public Dictionary<string, string> Headers { get; init; } = [];
    
    /// <summary>
    /// Names of variables that must not be empty: the request is not sent for a track that has no value for one of them
    /// (a search by album needs the album)
    /// </summary>
    public List<string> Needs { get; init; } = [];
    
    /// <summary>
    /// The path of the list of results (the answer itself when the path is empty). Without it the answer is the one result
    /// </summary>
    public string? Candidates { get; init; }
    
    /// <summary>
    /// The path inside a result to its data (the result itself when it is not set)
    /// </summary>
    public string? Item { get; init; }
    
    /// <summary>
    /// How to choose from the results. Without it the results that pass "require" and "skip" are used in the order of the answer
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
    /// Maps a value name to the path of its value in a result. The values are for "images" (and "label"): "{name}" in an address stands for the value (encoded).
    /// A path that leads to several values gives them joined with ", ". A result that lacks a value an address needs gives no picture through that address
    /// </summary>
    public Dictionary<string, string> Fields { get; init; } = [];
    
    /// <summary>
    /// Maps a value name to the changes of its text, applied one after another (a name, or a list with its arguments: ["replace", "a", "b"])
    /// </summary>
    public Dictionary<string, List<JsonElement>> Filters { get; init; } = [];
    
    /// <summary>
    /// For an album that is on several releases (or a recording that is on several albums): which one gives its values
    /// </summary>
    public VariantConfig? Variants { get; init; }
    
    /// <summary>
    /// The addresses of the picture of a result, the best first (a smaller size when the big one does not exist). The values of the
    /// track, "{size}" (the size the user chose, see "sizes" of the source) and the values of "fields" are filled in
    /// </summary>
    public List<string> Images { get; init; } = [];
    
    /// <summary>
    /// The path of a text in a result (or its variant) that names the album of the cover: it goes to the log
    /// </summary>
    public string? Label { get; init; }
}
