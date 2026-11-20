using System.Text.RegularExpressions;

namespace MusicWaffle.OfficialPlugins.LyricsLoader.Services;

/// <summary>
/// Regular expressions of the provider files. The options are letters, like in LyricsReloaded: i (ignore case),
/// s (a dot matches a line end), m (multiline), x (ignore white space in the pattern), e (only named groups),
/// d (right to left), l (culture invariant), j (ECMAScript), c (accepted, does nothing). A capital letter does nothing
/// </summary>
internal static class PatternOptions
{
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(2);
    
    /// <summary>
    /// Throws InvalidDataException when the pattern or the options are wrong
    /// </summary>
    public static Regex CreateRegex(string pattern, string? letters)
    {
        var options = RegexOptions.None;
        foreach (var letter in letters ?? string.Empty)
        {
            options |= letter switch
            {
                'i' => RegexOptions.IgnoreCase,
                's' => RegexOptions.Singleline,
                'm' => RegexOptions.Multiline,
                'x' => RegexOptions.IgnorePatternWhitespace,
                'e' => RegexOptions.ExplicitCapture,
                'd' => RegexOptions.RightToLeft,
                'l' => RegexOptions.CultureInvariant,
                'j' => RegexOptions.ECMAScript,
                _ => RegexOptions.None
            };
        }
        
        try
        {
            return new Regex(pattern, options, MatchTimeout);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException($"The pattern '{pattern}' is not a regular expression: {ex.Message}", ex);
        }
    }
}
