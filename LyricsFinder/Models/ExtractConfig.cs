using System.Text.Json;

namespace MusicWaffle.OfficialPlugins.LyricsFinder.Models;

/// <summary>
/// A way to find the lyrics in a page: an element ("element") or a regular expression ("pattern"), not both
/// </summary>
internal sealed class ExtractConfig
{
    /// <summary>
    /// Elements of the page: "div[data-lyrics-container=true]". The parts are the tag (optional) and one attribute test:
    /// [name] exists, [name=value], [name*=part], [name^=start], [name$=end]. The inner HTML of every element that is found is used
    /// </summary>
    public string? Element { get; init; }
    
    /// <summary>
    /// Elements to cut out of the ones that were found (same notation): a header or an ad in the middle of the lyrics
    /// </summary>
    public List<string> Exclude { get; init; } = [];
    
    /// <summary>
    /// A regular expression with a group named "lyrics": (?&lt;lyrics&gt;.*?)
    /// </summary>
    public string? Pattern { get; init; }
    
    /// <summary>
    /// Options of the pattern, as letters: i (ignore case), s (a dot matches a line end), m (multiline),
    /// x (ignore white space in the pattern), e (only named groups capture), d (right to left), l (culture invariant), j (ECMAScript)
    /// </summary>
    public string? Options { get; init; }
    
    /// <summary>
    /// Join every match (every element) instead of using the first. Elements: on by default, patterns: off by default
    /// </summary>
    public bool? All { get; init; }
    
    /// <summary>
    /// Applied to the found text before the filters of the request
    /// </summary>
    public List<JsonElement> Filters { get; init; } = [];
}
