using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using MusicWaffle.OfficialPlugins.AutoTagger.Models;

namespace MusicWaffle.OfficialPlugins.AutoTagger.Services;

/// <summary>
/// A template for a file name (without its extension), like "%artist% - %title%".
/// The text outside the % marks has to be in the name as it is (case does not matter, a run of spaces counts as one space).
/// The names between % marks say where a tag is: artist, title, album, albumartist, number (digits) and year (four digits).
/// Every name may be used once, and two names need some text between them. A name that fits is cut into the tags
/// </summary>
internal sealed partial class NameTemplate
{
    public string Text { get; }
    
    private const string NumberGroup = "number";
    private const string YearGroup = "year";
    
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);
    private static readonly string[] Names = ["artist", "title", "album", "albumartist", NumberGroup, YearGroup];
    
    private readonly Regex _regex;
    
    private NameTemplate(string text, Regex regex)
    {
        Text = text;
        _regex = regex;
    }
    
    /// <summary>
    /// Throws InvalidDataException when the template is not usable (no name, an unknown name, a name twice, two names side by side)
    /// </summary>
    public static NameTemplate Parse(string text)
    {
        var template = text.Trim();
        var pattern = new StringBuilder(@"^\s*");
        var used = new HashSet<string>(StringComparer.Ordinal);
        var position = 0;
        foreach (Match match in PlaceholderRegex().Matches(template))
        {
            var name = match.Groups["name"].Value.ToLowerInvariant();
            if (!Names.Contains(name))
            {
                throw new InvalidDataException($"The template '{template}' uses %{name}%, which is not known. The names are: {string.Join(", ", Names)}.");
            }
            if (!used.Add(name))
            {
                throw new InvalidDataException($"The template '{template}' uses %{name}% more than once.");
            }
            
            var literal = template[position..match.Index];
            if (literal.Length == 0 && used.Count > 1)
            {
                throw new InvalidDataException($"The template '{template}' needs some text between two names.");
            }
            
            pattern.Append(EscapeLiteral(literal)).Append(GetGroup(name));
            position = match.Index + match.Length;
        }
        if (used.Count == 0)
        {
            throw new InvalidDataException($"The template '{template}' has no name between % marks, for example %artist%.");
        }
        
        pattern.Append(EscapeLiteral(template[position..])).Append(@"\s*$");
        var regex = new Regex(pattern.ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeout);
        return new NameTemplate(template, regex);
    }
    
    /// <summary>
    /// The tags in the name, null when the name does not fit the template
    /// </summary>
    public TagValues? Read(string fileName)
    {
        Match match;
        try
        {
            match = _regex.Match(fileName);
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
        
        if (!match.Success)
        {
            return null;
        }
        
        var values = new TagValues
        {
            Artist = ReadText(match, "artist"),
            Title = ReadText(match, "title"),
            Album = ReadText(match, "album"),
            AlbumArtist = ReadText(match, "albumartist"),
            Number = ReadNumber(match),
            Year = ReadText(match, YearGroup)
        };
        
        // a name that has only blanks where the tags are fits no template
        return values.IsEmpty ? null : values;
    }
    
    private static string GetGroup(string name)
    {
        return name switch
        {
            NumberGroup => $@"(?<{name}>\d{{1,3}})",
            YearGroup => $@"(?<{name}>\d{{4}})",
            _ => $"(?<{name}>.+?)"
        };
    }
    
    /// <summary>
    /// The text as a pattern: it has to be there as it is, only a run of white space is any run of white space
    /// </summary>
    private static string EscapeLiteral(string literal)
    {
        return string.Join(@"\s+", WhiteSpaceRegex().Split(literal).Select(Regex.Escape));
    }
    
    private static string? ReadText(Match match, string group)
    {
        var text = match.Groups[group];
        if (!text.Success)
        {
            return null;
        }
        else
        {
            var cleaned = WhiteSpaceRegex().Replace(text.Value, " ").Trim();
            return cleaned.Length > 0 ? cleaned : null;
        }
    }
    
    /// <summary>
    /// "007" is "7"; 0 is no track number
    /// </summary>
    private static string? ReadNumber(Match match)
    {
        var text = ReadText(match, NumberGroup);
        return text != null && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0
            ? number.ToString(CultureInfo.InvariantCulture)
            : null;
    }
    
    [GeneratedRegex(@"%(?<name>[A-Za-z]+)%")]
    private static partial Regex PlaceholderRegex();
    
    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpaceRegex();
}
