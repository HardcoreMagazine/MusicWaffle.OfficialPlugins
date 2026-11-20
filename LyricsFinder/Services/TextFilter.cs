using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MusicWaffle.OfficialPlugins.LyricsFinder.Services;

/// <summary>
/// A change of a text, written in a provider file as a name ("lowercase") or as a list with the arguments (["replace", "&amp;", "and"]).
/// The names: lowercase, uppercase, trim, replace [from, to], regex [pattern, replacement, options], before [text, ...] (keeps what is
/// in front of the first of the texts), strip accents, strip brackets, strip html, decode html, unescape (backslash escapes of
/// a script text: \n \" é), collapse lines (no more than one empty line in a row)
/// </summary>
internal sealed partial class TextFilter
{
    private readonly Func<string, string> _apply;
    
    private TextFilter(Func<string, string> apply)
    {
        _apply = apply;
    }
    
    /// <summary>
    /// Throws InvalidDataException when the filter is not known or has the wrong arguments
    /// </summary>
    public static TextFilter Parse(JsonElement element)
    {
        var parts = ReadParts(element);
        var name = parts[0].Trim().ToLowerInvariant();
        var arguments = parts.Skip(1).ToList();
        return name switch
        {
            "lowercase" => Create(name, arguments, 0, x => x.ToLowerInvariant()),
            "uppercase" => Create(name, arguments, 0, x => x.ToUpperInvariant()),
            "trim" => Create(name, arguments, 0, x => x.Trim()),
            "replace" => Create(name, arguments, 2, x => x.Replace(arguments[0], arguments[1], StringComparison.Ordinal)),
            "regex" => CreateRegexFilter(arguments),
            "before" => CreateBefore(arguments),
            "strip accents" => Create(name, arguments, 0, StripAccents),
            "strip brackets" => Create(name, arguments, 0, x => BracketsRegex().Replace(x, string.Empty).Trim()),
            "strip html" => Create(name, arguments, 0, StripHtml),
            "decode html" => Create(name, arguments, 0, WebUtility.HtmlDecode),
            "unescape" => Create(name, arguments, 0, Unescape),
            "collapse lines" => Create(name, arguments, 0, x => ManyLinesRegex().Replace(x.ReplaceLineEndings("\n"), "\n\n")),
            _ => throw new InvalidDataException($"The filter '{name}' does not exist.")
        };
    }
    
    public static IReadOnlyList<TextFilter> ParseAll(IEnumerable<JsonElement> elements)
    {
        return elements.Select(Parse).ToList();
    }
    
    public static string ApplyAll(IReadOnlyList<TextFilter> filters, string text)
    {
        var result = text;
        foreach (var filter in filters)
        {
            result = filter.Apply(result);
        }
        
        return result;
    }
    
    public string Apply(string text)
    {
        return _apply(text);
    }
    
    private static List<string> ReadParts(JsonElement element)
    {
        var parts = new List<string>();
        if (element.ValueKind == JsonValueKind.String)
        {
            parts.Add(element.GetString() ?? string.Empty);
        }
        else
        {
            if (element.ValueKind == JsonValueKind.Array)
            {
                foreach (var part in element.EnumerateArray())
                {
                    parts.Add(part.ValueKind == JsonValueKind.String
                        ? part.GetString() ?? string.Empty
                        : throw new InvalidDataException($"A filter is a name and texts: {element.GetRawText()}"));
                }
            }
        }
        
        if (parts.Count == 0)
        {
            throw new InvalidDataException($"A filter is a name or a list that starts with a name: {element.GetRawText()}");
        }
        
        return parts;
    }
    
    private static TextFilter Create(string name, List<string> arguments, int count, Func<string, string> apply)
    {
        if (arguments.Count != count)
        {
            throw new InvalidDataException($"The filter '{name}' takes {count} argument(s), not {arguments.Count}.");
        }
        
        return new TextFilter(apply);
    }
    
    private static TextFilter CreateRegexFilter(List<string> arguments)
    {
        if (arguments.Count is < 2 or > 3)
        {
            throw new InvalidDataException("The filter 'regex' takes a pattern, a replacement and (optional) options.");
        }
        
        var regex = PatternOptions.CreateRegex(arguments[0], arguments.Count == 3 ? arguments[2] : null);
        var replacement = arguments[1];
        return new TextFilter(x => regex.Replace(x, replacement));
    }
    
    private static TextFilter CreateBefore(List<string> arguments)
    {
        if (arguments.Count == 0 || arguments.Any(string.IsNullOrEmpty))
        {
            throw new InvalidDataException("The filter 'before' takes one or more texts.");
        }
        
        return new TextFilter(x =>
        {
            var end = arguments.Select(a => x.IndexOf(a, StringComparison.OrdinalIgnoreCase)).Where(i => i >= 0).DefaultIfEmpty(-1).Min();
            return end >= 0 ? x[..end].TrimEnd() : x;
        });
    }
    
    private static string StripAccents(string text)
    {
        var builder = new StringBuilder();
        foreach (var character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }
        
        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
    
    private static string StripHtml(string text)
    {
        var withoutComments = HtmlCommentRegex().Replace(text, string.Empty);
        var withBreaks = HtmlBreakRegex().Replace(withoutComments, "\n");
        return HtmlTagRegex().Replace(withBreaks, string.Empty);
    }
    
    private static string Unescape(string text)
    {
        return EscapeRegex().Replace(text, match =>
        {
            if (match.Groups["unicode"].Success)
            {
                return ((char)Convert.ToInt32(match.Groups["unicode"].Value, 16)).ToString();
            }
            if (match.Groups["hex"].Success)
            {
                return ((char)Convert.ToInt32(match.Groups["hex"].Value, 16)).ToString();
            }
            
            var character = match.Groups["character"].Value;
            return character switch
            {
                "n" => "\n",
                "r" => "\r",
                "t" => "\t",
                "b" => "\b",
                "f" => "\f",
                _ => character
            };
        });
    }
    
    [GeneratedRegex(@"\([^)]*\)|\[[^\]]*\]")]
    private static partial Regex BracketsRegex();
    
    [GeneratedRegex(@"<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex HtmlCommentRegex();
    
    [GeneratedRegex(@"<br\s*/?>[ \t]*(?:\r?\n)?|</(?:p|div)>", RegexOptions.IgnoreCase)]
    private static partial Regex HtmlBreakRegex();
    
    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex HtmlTagRegex();
    
    [GeneratedRegex(@"\\(?:u(?<unicode>[0-9a-fA-F]{4})|x(?<hex>[0-9a-fA-F]{2})|(?<character>.))", RegexOptions.Singleline)]
    private static partial Regex EscapeRegex();
    
    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex ManyLinesRegex();
}
