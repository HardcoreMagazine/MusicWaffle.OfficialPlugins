using System.Text.RegularExpressions;

namespace MusicWaffle.OfficialPlugins.LyricsFinder.Services;

/// <summary>
/// Text helpers for lyrics
/// </summary>
internal static partial class LyricsText
{
    /// <summary>
    /// Null for a text that is empty, otherwise the text with "\n" line ends and without the empty lines around it
    /// </summary>
    public static string? Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }
        
        return text.ReplaceLineEndings("\n").Trim();
    }
    
    /// <summary>
    /// LRC text without the "[mm:ss.xx]" marks and without the "[ar:...]" information lines
    /// </summary>
    public static string StripTimestamps(string synced)
    {
        var lines = new List<string>();
        foreach (var line in synced.ReplaceLineEndings("\n").Split('\n'))
        {
            if (!InfoTagRegex().IsMatch(line.Trim()))
            {
                lines.Add(TimestampRegex().Replace(line, string.Empty));
            }
        }
        
        return string.Join('\n', lines).Trim();
    }

    /// <summary>
    /// The text without the lines that are only a tag in square brackets ("[Verse 1]", "[Chorus]", "[Bridge: Artist]"). The empty
    /// lines around a tag are not doubled. Null when nothing is left
    /// </summary>
    public static string? StripSectionTags(string text)
    {
        var lines = new List<string>();
        foreach (var line in text.ReplaceLineEndings("\n").Split('\n'))
        {
            if (!SectionTagRegex().IsMatch(line))
            {
                lines.Add(line);
            }
        }

        return Normalize(ManyLinesRegex().Replace(string.Join('\n', lines), "\n\n"));
    }

    [GeneratedRegex(@"^(\[\d{1,3}:\d{2}(?:[.:]\d{1,3})?\])+ ?")]
    private static partial Regex TimestampRegex();
    
    [GeneratedRegex(@"^\[(?:ar|ti|al|au|by|offset|length|re|ve):.*\]$", RegexOptions.IgnoreCase)]
    private static partial Regex InfoTagRegex();

    [GeneratedRegex(@"^[ \t]*\[[^\]]*\][ \t]*$")]
    private static partial Regex SectionTagRegex();

    [GeneratedRegex(@"\n(?:[ \t]*\n){2,}")]
    private static partial Regex ManyLinesRegex();
}
