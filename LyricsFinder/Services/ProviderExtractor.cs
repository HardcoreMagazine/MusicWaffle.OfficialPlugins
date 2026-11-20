using System.Text.RegularExpressions;
using MusicWaffle.OfficialPlugins.LyricsLoader.Models;

namespace MusicWaffle.OfficialPlugins.LyricsLoader.Services;

/// <summary>
/// One way to find the lyrics in a page: the elements a selector picks (without the parts that are cut out), or the
/// group "lyrics" of a regular expression. Then the filters of the extractor change the text
/// </summary>
internal sealed class ProviderExtractor
{
    private readonly HtmlSelector? _selector;
    private readonly IReadOnlyList<HtmlSelector> _excludes;
    private readonly Regex? _regex;
    private readonly bool _isAll;
    private readonly IReadOnlyList<TextFilter> _filters;
    
    /// <summary>
    /// Throws InvalidDataException when the configuration is wrong
    /// </summary>
    public ProviderExtractor(ExtractConfig config)
    {
        if ((config.Element == null) == (config.Pattern == null))
        {
            throw new InvalidDataException("An entry of 'extract' needs 'element' or 'pattern', not both and not none.");
        }
        
        _excludes = config.Exclude.Select(HtmlSelector.Parse).ToList();
        _filters = TextFilter.ParseAll(config.Filters);
        if (config.Element != null)
        {
            _selector = HtmlSelector.Parse(config.Element);
            _isAll = config.All ?? true;
        }
        else
        {
            _regex = PatternOptions.CreateRegex(config.Pattern!, config.Options);
            _isAll = config.All ?? false;
            if (!_regex.GetGroupNames().Contains("lyrics"))
            {
                throw new InvalidDataException($"The pattern '{config.Pattern}' needs a group named lyrics: (?<lyrics>...).");
            }
        }
    }
    
    /// <summary>
    /// Null when the page has nothing that fits
    /// </summary>
    public string? Extract(string page)
    {
        var parts = _selector != null ? FindElements(page, _selector) : FindMatches(page, _regex!);
        if (parts.Count == 0)
        {
            return null;
        }
        
        var text = string.Join('\n', _isAll ? parts : parts.Take(1));
        return TextFilter.ApplyAll(_filters, text);
    }
    
    private List<string> FindElements(string page, HtmlSelector selector)
    {
        var parts = new List<string>();
        foreach (var inner in HtmlElements.FindInner(page, selector))
        {
            var cleaned = inner;
            foreach (var exclude in _excludes)
            {
                cleaned = HtmlElements.Remove(cleaned, exclude);
            }
            parts.Add(cleaned);
        }
        
        return parts;
    }
    
    private static List<string> FindMatches(string page, Regex regex)
    {
        var parts = new List<string>();
        foreach (Match match in regex.Matches(page))
        {
            if (match.Groups["lyrics"].Success)
            {
                parts.Add(match.Groups["lyrics"].Value);
            }
        }
        
        return parts;
    }
}
