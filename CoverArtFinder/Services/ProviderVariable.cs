using System.Globalization;
using MusicWaffle.OfficialPlugins.CoverArtFinder.Models;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// A value for the web addresses of a source: a part of the track, changed by filters
/// </summary>
internal sealed class ProviderVariable
{
    /// <summary>
    /// The size of the picture the user chose: filled from "sizes" of the source, so it is not a type of a variable
    /// </summary>
    public const string SizeName = "size";
    
    /// <summary>
    /// The values that exist without being listed in a provider file
    /// </summary>
    public static readonly IReadOnlyList<string> BuiltInNames = ["artist", "albumartist", "title", "album", "duration", "query"];
    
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
        
        if (string.Equals(name, SizeName, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"'{SizeName}' is the size of the picture: it is not a name for a variable.");
        }
        
        Name = name;
        _type = type;
        _filters = TextFilter.ParseAll(config.Filters);
    }
    
    /// <summary>
    /// The built-in values of the track and the size, then the variables of the file (a variable of the same name replaces the built-in value)
    /// </summary>
    /// <param name="sizes">"sizes" of the source: what "{size}" stands for</param>
    public static Dictionary<string, string> CreateValues(IReadOnlyList<ProviderVariable> variables, CoverQuery query, IReadOnlyDictionary<string, string> sizes)
    {
        var values = BuiltInNames.ToDictionary(x => x, x => GetBaseValue(x, query));
        foreach (var variable in variables)
        {
            values[variable.Name] = TextFilter.ApplyAll(variable._filters, GetBaseValue(variable._type, query));
        }
        
        values[SizeName] = sizes.TryGetValue(query.Size, out var size) ? size : string.Empty;
        return values;
    }
    
    private static string GetBaseValue(string type, CoverQuery query)
    {
        return type switch
        {
            "artist" => query.Artist,
            "albumartist" => query.AlbumArtist,
            "title" => query.Title,
            "album" => query.Album,
            "duration" => query.Duration > 0 ? ((int)Math.Round(query.Duration)).ToString(CultureInfo.InvariantCulture) : string.Empty,
            _ => query.Album.Length > 0
                ? $"{query.AlbumArtist} - {query.Album}"
                : string.Join(" - ", new[] { query.Artist, query.Title }.Where(x => !string.IsNullOrWhiteSpace(x)))
        };
    }
}
