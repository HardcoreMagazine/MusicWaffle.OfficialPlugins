using System.Text.RegularExpressions;
using MusicWaffle.OfficialPlugins.LyricsLoader.Models;

namespace MusicWaffle.OfficialPlugins.LyricsLoader.Services;

/// <summary>
/// Picks tags of a page: the tag name (optional) and one attribute test (optional). "div", "[data-x]" (has the attribute),
/// "div[data-x=true]" (is), "[class*=Lyrics]" (contains), "[class^=Lyrics]" (starts with), "[class$=Box]" (ends with).
/// The value may be in quotes. Names and values are compared exactly, tag names are not case sensitive
/// </summary>
internal sealed partial class HtmlSelector
{
    private readonly string? _tag;
    private readonly string? _attribute;
    private readonly string _operator;
    private readonly string _value;
    
    private HtmlSelector(string? tag, string? attribute, string selectorOperator, string value)
    {
        _tag = tag;
        _attribute = attribute;
        _operator = selectorOperator;
        _value = value;
    }
    
    /// <summary>
    /// Throws InvalidDataException when the text is not a selector
    /// </summary>
    public static HtmlSelector Parse(string text)
    {
        var match = SelectorRegex().Match(text);
        var tag = match.Groups["tag"].Success ? match.Groups["tag"].Value.ToLowerInvariant() : null;
        var attribute = match.Groups["name"].Success ? match.Groups["name"].Value.ToLowerInvariant() : null;
        if (!match.Success || (tag == null && attribute == null))
        {
            throw new InvalidDataException($"'{text}' is not a selector. Examples: div, [data-x], div[data-x=true], [class*=Lyrics].");
        }
        
        var value = match.Groups["value"].Success ? match.Groups["value"].Value.Trim() : string.Empty;
        if (value.Length >= 2 && (value[0] == '"' || value[0] == '\'') && value[^1] == value[0])
        {
            value = value[1..^1];
        }
        
        return new HtmlSelector(tag, attribute, match.Groups["operator"].Success ? match.Groups["operator"].Value : string.Empty, value);
    }
    
    public bool IsMatch(HtmlTag tag)
    {
        if (tag.IsEnd || (_tag != null && _tag != tag.Name))
        {
            return false;
        }
        if (_attribute == null)
        {
            return true;
        }
        if (!tag.Attributes.TryGetValue(_attribute, out var actual))
        {
            return false;
        }
        
        return _operator switch
        {
            "=" => actual == _value,
            "*=" => actual.Contains(_value, StringComparison.Ordinal),
            "^=" => actual.StartsWith(_value, StringComparison.Ordinal),
            "$=" => actual.EndsWith(_value, StringComparison.Ordinal),
            _ => true
        };
    }
    
    [GeneratedRegex(@"^\s*(?<tag>[A-Za-z][A-Za-z0-9-]*)?\s*(?:\[\s*(?<name>[^\]=*^$\s]+)\s*(?:(?<operator>[*^$]?=)\s*(?<value>""[^""]*""|'[^']*'|[^\]]*?))?\s*\])?\s*$")]
    private static partial Regex SelectorRegex();
}
