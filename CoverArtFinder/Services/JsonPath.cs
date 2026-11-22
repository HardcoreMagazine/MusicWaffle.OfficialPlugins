using System.Globalization;
using System.Text.Json;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// Paths into a JSON document: "response.sections.0.hits" (a number is a place in a list), "artists.*.name" ("*" = every element
/// of a list). An empty path is the element itself. A path that leads nowhere gives nothing
/// </summary>
internal static class JsonPath
{
    /// <summary>
    /// Every element the path leads to
    /// </summary>
    public static IReadOnlyList<JsonElement> Resolve(JsonElement root, string? path)
    {
        var current = new List<JsonElement> { root };
        if (!string.IsNullOrEmpty(path))
        {
            foreach (var segment in path.Split('.'))
            {
                var next = new List<JsonElement>();
                foreach (var element in current)
                {
                    Step(element, segment, next);
                }
                current = next;
            }
        }
        
        return current;
    }
    
    /// <summary>
    /// The first element the path leads to
    /// </summary>
    public static JsonElement? First(JsonElement root, string? path)
    {
        var found = Resolve(root, path);
        return found.Count > 0 ? found[0] : null;
    }
    
    /// <summary>
    /// The first value that can be read as text (a text, a number, true or false), otherwise null
    /// </summary>
    public static string? GetText(JsonElement root, string? path)
    {
        return GetTexts(root, path).FirstOrDefault();
    }
    
    /// <summary>
    /// Every value the path leads to, as text; the ones that are not a text, a number or a flag are left out
    /// </summary>
    public static IReadOnlyList<string> GetTexts(JsonElement root, string? path)
    {
        var texts = new List<string>();
        foreach (var element in Resolve(root, path))
        {
            var text = ToText(element);
            if (text != null)
            {
                texts.Add(text);
            }
        }
        
        return texts;
    }
    
    /// <summary>
    /// The first value that is a number or a text that holds a number, otherwise null
    /// </summary>
    public static double? GetNumber(JsonElement root, string? path)
    {
        var element = First(root, path);
        if (element is { ValueKind: JsonValueKind.Number } number)
        {
            return number.GetDouble();
        }
        if (element is { ValueKind: JsonValueKind.String } text 
            && double.TryParse(text.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed;
        }
        
        return null;
    }
    
    /// <summary>
    /// The same value (a text, a number, true or false)?
    /// </summary>
    public static bool AreEqual(JsonElement first, JsonElement second)
    {
        if (first.ValueKind != second.ValueKind)
        {
            return false;
        }
        
        return first.ValueKind switch
        {
            JsonValueKind.String => string.Equals(first.GetString(), second.GetString(), StringComparison.Ordinal),
            JsonValueKind.Number => first.GetDouble() == second.GetDouble(),
            JsonValueKind.True or JsonValueKind.False or JsonValueKind.Null => true,
            _ => false
        };
    }
    
    private static string? ToText(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => element.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => null
        };
    }
    
    private static void Step(JsonElement element, string segment, List<JsonElement> result)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            if (segment == "*")
            {
                result.AddRange(element.EnumerateArray());
            }
            else
            {
                if (int.TryParse(segment, out var index) && index >= 0 && index < element.GetArrayLength())
                {
                    result.Add(element[index]);
                }
            }
        }
        else
        {
            if (element.ValueKind == JsonValueKind.Object && element.TryGetProperty(segment, out var value))
            {
                result.Add(value);
            }
        }
    }
}
