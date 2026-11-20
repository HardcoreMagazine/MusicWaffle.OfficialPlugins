using System.Globalization;
using MusicWaffle.OfficialPlugins.LyricsLoader.Models;

namespace MusicWaffle.OfficialPlugins.LyricsLoader.Services;

/// <summary>
/// A value for the web addresses of a source: a part of the track, changed by filters
/// </summary>
internal sealed class ProviderVariable
{
    /// <summary>
    /// The values that exist without being listed in a provider file
    /// </summary>
    public static readonly IReadOnlyList<string> BuiltInNames = ["artist", "title", "album", "duration", "query"];
    
    public string Name { get; }
    
    private readonly string _type;
    private readonly IReadOnlyList<TextFilter> _filters;
    
    /// <summary>
    /// Throws InvalidDataException when the type is not one of the built-in names or a filter is wrong
    /// </summary>
    public ProviderVariable(string name, VariableConfig config)
    {
        var type = config.Type.Trim().ToLowerInvariant();
        if (!BuiltInNames.Contains(type))
        {
            throw new InvalidDataException($"The variable '{name}' has the type '{config.Type}'. The types are: {string.Join(", ", BuiltInNames)}.");
        }
        
        Name = name;
        _type = type;
        _filters = TextFilter.ParseAll(config.Filters);
    }
    
    /// <summary>
    /// The built-in values of the track, then the variables of the file (a variable of the same name replaces the built-in value)
    /// </summary>
    public static Dictionary<string, string> CreateValues(IReadOnlyList<ProviderVariable> variables, LyricsQuery query)
    {
        var values = BuiltInNames.ToDictionary(x => x, x => GetBaseValue(x, query));
        foreach (var variable in variables)
        {
            values[variable.Name] = TextFilter.ApplyAll(variable._filters, GetBaseValue(variable._type, query));
        }
        
        return values;
    }
    
    private static string GetBaseValue(string type, LyricsQuery query)
    {
        return type switch
        {
            "artist" => query.Artist,
            "title" => query.Title,
            "album" => query.Album,
            "duration" => query.Duration > 0 ? ((int)Math.Round(query.Duration)).ToString(CultureInfo.InvariantCulture) : string.Empty,
            _ => string.Join(" - ", new[] { query.Artist, query.Title }.Where(x => !string.IsNullOrWhiteSpace(x)))
        };
    }
}
