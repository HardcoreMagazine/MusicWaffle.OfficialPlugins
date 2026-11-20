using System.Text.Json;

namespace MusicWaffle.OfficialPlugins.LyricsFinder.Services;

/// <summary>
/// A test a text has to pass to be lyrics, written in a provider file as a list: ["contains", "text"] (not case-sensitive),
/// ["not contains", "text"], ["matches", "regex", "options"], ["not matches", "regex", "options"] (the options are optional)
/// </summary>
internal sealed class TextValidation
{
    private readonly Func<string, bool> _test;
    
    private TextValidation(Func<string, bool> test)
    {
        _test = test;
    }
    
    /// <summary>
    /// Throws InvalidDataException when the test is not known or has the wrong arguments
    /// </summary>
    public static TextValidation Parse(JsonElement element)
    {
        var parts = new List<string>();
        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var part in element.EnumerateArray())
            {
                parts.Add(part.ValueKind == JsonValueKind.String
                    ? part.GetString() ?? string.Empty
                    : throw new InvalidDataException($"A validation is a name and texts: {element.GetRawText()}"));
            }
        }
        
        if (parts.Count < 2 || parts.Count > 3)
        {
            throw new InvalidDataException($"A validation is a list: [\"contains\", \"text\"] or [\"matches\", \"regex\", \"options\"]: {element.GetRawText()}");
        }
        
        var name = parts[0].Trim().ToLowerInvariant();
        var argument = parts[1];
        var options = parts.Count == 3 ? parts[2] : null;
        return name switch
        {
            "contains" => new TextValidation(x => x.Contains(argument, StringComparison.OrdinalIgnoreCase)),
            "not contains" => new TextValidation(x => !x.Contains(argument, StringComparison.OrdinalIgnoreCase)),
            "matches" => CreateMatch(argument, options, true),
            "not matches" => CreateMatch(argument, options, false),
            _ => throw new InvalidDataException($"The validation '{name}' does not exist.")
        };
    }
    
    public static IReadOnlyList<TextValidation> ParseAll(IEnumerable<JsonElement> elements)
    {
        return elements.Select(Parse).ToList();
    }
    
    public static bool AreAllPassed(IReadOnlyList<TextValidation> validations, string text)
    {
        return validations.All(x => x.IsPassed(text));
    }
    
    public bool IsPassed(string text)
    {
        return _test(text);
    }
    
    private static TextValidation CreateMatch(string pattern, string? options, bool expected)
    {
        var regex = PatternOptions.CreateRegex(pattern, options);
        return new TextValidation(x => regex.IsMatch(x) == expected);
    }
}
