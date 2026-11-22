using System.Text.Json;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Models;

/// <summary>
/// A value for the web addresses of a source: a part of the track, changed by filters
/// </summary>
internal sealed class VariableConfig
{
    /// <summary>
    /// What the value starts as: "artist", "albumartist", "title", "album", "duration" or "query"
    /// </summary>
    public string Type { get; init; } = string.Empty;
    
    /// <summary>
    /// Applied one after another. A filter is a name ("lowercase") or a list with its arguments (["replace", "&amp;", "and"])
    /// </summary>
    public List<JsonElement> Filters { get; init; } = [];
}
