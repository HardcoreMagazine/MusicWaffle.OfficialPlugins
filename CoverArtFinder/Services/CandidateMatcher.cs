using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// Tells how much a title or an artist of a search result looks like the one of the track
/// </summary>
internal static partial class CandidateMatcher
{
    /// <summary>
    /// 0 (not alike) - 1 (the same). Brackets, accents, case and punctuation do not count; one text inside the other
    /// counts when it is at least half as long. The caller decides how much is enough
    /// </summary>
    public static double Similarity(string requested, string found)
    {
        var first = Normalize(requested);
        var second = Normalize(found);
        if (first.Length == 0 || second.Length == 0)
        {
            return 0;
        }
        if (first == second)
        {
            return 1;
        }
        
        var shorter = first.Length <= second.Length ? first : second;
        var longer = first.Length <= second.Length ? second : first;
        if (shorter.Length >= 3 && shorter.Length * 2 >= longer.Length && longer.Contains(shorter, StringComparison.Ordinal))
        {
            return 0.85;
        }
        
        return 1.0 - (double)Distance(first, second) / longer.Length;
    }
    
    /// <summary>
    /// The best of several found texts (a song can have several artists)
    /// </summary>
    public static double BestSimilarity(string requested, IEnumerable<string> found)
    {
        return found.Select(x => Similarity(requested, x)).DefaultIfEmpty(0).Max();
    }
    
    /// <summary>
    /// Lower case letters and digits only, without accents and without what is in brackets: "Café (Live) [HD]" is "cafe"
    /// </summary>
    private static string Normalize(string text)
    {
        var withoutBrackets = BracketsRegex().Replace(text, string.Empty);
        var builder = new StringBuilder();
        foreach (var character in withoutBrackets.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }
        
        return builder.ToString();
    }
    
    /// <summary>
    /// Edit distance: how many letters have to be added, removed or changed to turn one text into the other
    /// </summary>
    private static int Distance(string first, string second)
    {
        var previous = new int[second.Length + 1];
        var current = new int[second.Length + 1];
        for (var j = 0; j <= second.Length; j++)
        {
            previous[j] = j;
        }
        
        for (var i = 1; i <= first.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= second.Length; j++)
            {
                var cost = first[i - 1] == second[j - 1] ? 0 : 1;
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
            }
            (previous, current) = (current, previous);
        }
        
        return previous[second.Length];
    }
    
    [GeneratedRegex(@"\([^)]*\)|\[[^\]]*\]")]
    private static partial Regex BracketsRegex();
}
