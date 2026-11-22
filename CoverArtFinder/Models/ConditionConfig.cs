using System.Text.Json;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Models;

/// <summary>
/// A condition a result of a search has to meet: the value at the path is (or is not) the given one
/// </summary>
internal sealed class ConditionConfig
{
    public string Path { get; init; } = string.Empty;
    
    /// <summary>
    /// The value must be this one (a text, a number, true or false)
    /// </summary>
    public JsonElement? Is { get; init; }
    
    /// <summary>
    /// The value must not be this one. A value that is not there is not this one
    /// </summary>
    public JsonElement? IsNot { get; init; }
}
