using System.Text.RegularExpressions;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// Web addresses with placeholders: "https://example.com/api?artist={artist}&amp;title={title}". "{name}" is replaced by the
/// value of the variable, encoded for a web address; "{name|raw}" is replaced as it is. A "name=value" pair of the query
/// whose placeholders are all empty is left out
/// </summary>
internal static partial class UrlTemplate
{
    /// <summary>
    /// The names of the variables the template uses
    /// </summary>
    public static IReadOnlyList<string> GetNames(string template)
    {
        return PlaceholderRegex().Matches(template).Select(x => x.Groups["name"].Value).Distinct().ToList();
    }
    
    /// <summary>
    /// Throws InvalidDataException when the template uses a variable that is not in "values"
    /// </summary>
    public static string Render(string template, IReadOnlyDictionary<string, string> values)
    {
        var split = template.IndexOf('?');
        if (split < 0)
        {
            return Fill(template, values);
        }
        
        var address = Fill(template[..split], values);
        var pairs = new List<string>();
        foreach (var pair in template[(split + 1)..].Split('&'))
        {
            if (!IsEmpty(pair, values))
            {
                pairs.Add(Fill(pair, values));
            }
        }
        
        return pairs.Count > 0 ? $"{address}?{string.Join('&', pairs)}" : address;
    }
    
    private static bool IsEmpty(string pair, IReadOnlyDictionary<string, string> values)
    {
        var placeholders = PlaceholderRegex().Matches(pair);
        return placeholders.Count > 0 && placeholders.All(x => string.IsNullOrEmpty(GetValue(x.Groups["name"].Value, values)));
    }
    
    private static string Fill(string text, IReadOnlyDictionary<string, string> values)
    {
        return PlaceholderRegex().Replace(text, match =>
        {
            var value = GetValue(match.Groups["name"].Value, values);
            return match.Groups["raw"].Success ? value : Uri.EscapeDataString(value);
        });
    }
    
    private static string GetValue(string name, IReadOnlyDictionary<string, string> values)
    {
        if (!values.TryGetValue(name, out var value))
        {
            throw new InvalidDataException($"The web address uses {{{name}}}, which is not a variable of the source.");
        }
        
        return value;
    }
    
    [GeneratedRegex(@"\{(?<name>[A-Za-z_][A-Za-z0-9_]*)(?<raw>\|raw)?\}")]
    private static partial Regex PlaceholderRegex();
}
