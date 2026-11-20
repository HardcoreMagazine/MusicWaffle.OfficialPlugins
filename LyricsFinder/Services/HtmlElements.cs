using System.Text;
using MusicWaffle.OfficialPlugins.LyricsLoader.Models;

namespace MusicWaffle.OfficialPlugins.LyricsLoader.Services;

/// <summary>
/// Finds elements in a page without a library: reads the tags, follows the nesting, knows tags without an end (br, img)
/// and skips comments and the content of script and style. It does not repair broken pages: an element that is never
/// closed ends with the page
/// </summary>
internal static class HtmlElements
{
    private static readonly HashSet<string> VoidNames = new(StringComparer.Ordinal)
    {
        "area", "base", "br", "col", "embed", "hr", "img", "input", "link", "meta", "param", "source", "track", "wbr"
    };
    
    private static readonly string[] RawTextNames = ["script", "style"];
    
    /// <summary>
    /// What is inside every element the selector picks. An element inside a picked one is not picked again
    /// </summary>
    public static IReadOnlyList<string> FindInner(string html, HtmlSelector selector)
    {
        return FindRanges(html, selector).Select(x => html[x.InnerStart..x.InnerEnd]).ToList();
    }
    
    /// <summary>
    /// The page without the elements the selector picks (and what is inside of them)
    /// </summary>
    public static string Remove(string html, HtmlSelector selector)
    {
        var result = new StringBuilder();
        var position = 0;
        foreach (var range in FindRanges(html, selector))
        {
            result.Append(html, position, range.OuterStart - position);
            position = range.OuterEnd;
        }
        
        result.Append(html, position, html.Length - position);
        return result.ToString();
    }
    
    private static List<(int OuterStart, int InnerStart, int InnerEnd, int OuterEnd)> FindRanges(string html, HtmlSelector selector)
    {
        var tags = ReadTags(html);
        var ranges = new List<(int OuterStart, int InnerStart, int InnerEnd, int OuterEnd)>();
        var coveredUntil = 0;
        for (var i = 0; i < tags.Count; i++)
        {
            if (tags[i].Start >= coveredUntil && selector.IsMatch(tags[i]))
            {
                var range = FindRange(html, tags, i);
                ranges.Add(range);
                coveredUntil = range.OuterEnd;
            }
        }
        
        return ranges;
    }
    
    private static (int OuterStart, int InnerStart, int InnerEnd, int OuterEnd) FindRange(string html, List<HtmlTag> tags, int index)
    {
        var start = tags[index];
        if (start.IsSelfClosing || VoidNames.Contains(start.Name))
        {
            return (start.Start, start.End, start.End, start.End);
        }
        
        var depth = 1;
        for (var i = index + 1; i < tags.Count; i++)
        {
            var next = tags[i];
            if (next.Name == start.Name)
            {
                if (next.IsEnd)
                {
                    depth--;
                    if (depth == 0)
                    {
                        return (start.Start, start.End, next.Start, next.End);
                    }
                }
                else
                {
                    if (!next.IsSelfClosing)
                    {
                        depth++;
                    }
                }
            }
        }
        
        return (start.Start, start.End, html.Length, html.Length);
    }
    
    private static List<HtmlTag> ReadTags(string html)
    {
        var tags = new List<HtmlTag>();
        var position = 0;
        while (position < html.Length)
        {
            var open = html.IndexOf('<', position);
            position = open < 0 ? html.Length : ReadMarkup(html, open, tags);
        }
        
        return tags;
    }
    
    /// <summary>
    /// Reads what starts with the "&lt;" at "open" and gives the place where the reading goes on
    /// </summary>
    private static int ReadMarkup(string html, int open, List<HtmlTag> tags)
    {
        if (string.CompareOrdinal(html, open, "<!--", 0, 4) == 0)
        {
            var commentEnd = html.IndexOf("-->", open + 4, StringComparison.Ordinal);
            return commentEnd < 0 ? html.Length : commentEnd + 3;
        }
        if (open + 1 >= html.Length)
        {
            return html.Length;
        }
        
        var next = html[open + 1];
        if (next is '!' or '?')
        {
            var declarationEnd = html.IndexOf('>', open);
            return declarationEnd < 0 ? html.Length : declarationEnd + 1;
        }
        if (next == '/')
        {
            return ReadEndTag(html, open, tags);
        }
        
        return char.IsAsciiLetter(next) ? ReadStartTag(html, open, tags) : open + 1;
    }
    
    private static int ReadEndTag(string html, int open, List<HtmlTag> tags)
    {
        var nameStart = open + 2;
        if (nameStart >= html.Length || !char.IsAsciiLetter(html[nameStart]))
        {
            return open + 1;
        }
        
        var nameEnd = ReadName(html, nameStart);
        var close = html.IndexOf('>', nameEnd);
        if (close < 0)
        {
            return html.Length;
        }
        
        tags.Add(new HtmlTag
        {
            Name = html[nameStart..nameEnd].ToLowerInvariant(),
            IsEnd = true,
            Start = open,
            End = close + 1
        });
        return close + 1;
    }
    
    private static int ReadStartTag(string html, int open, List<HtmlTag> tags)
    {
        var nameStart = open + 1;
        var nameEnd = ReadName(html, nameStart);
        var attributes = new Dictionary<string, string>(StringComparer.Ordinal);
        var isSelfClosing = false;
        var index = nameEnd;
        while (index < html.Length && html[index] != '>')
        {
            if (char.IsWhiteSpace(html[index]))
            {
                index++;
            }
            else
            {
                if (html[index] == '/')
                {
                    isSelfClosing = index + 1 < html.Length && html[index + 1] == '>';
                    index++;
                }
                else
                {
                    index = ReadAttribute(html, index, attributes);
                }
            }
        }
        
        if (index >= html.Length)
        {
            return html.Length;
        }
        
        var name = html[nameStart..nameEnd].ToLowerInvariant();
        tags.Add(new HtmlTag
        {
            Name = name,
            IsSelfClosing = isSelfClosing,
            Start = open,
            End = index + 1,
            Attributes = attributes
        });
        
        if (isSelfClosing || !RawTextNames.Contains(name))
        {
            return index + 1;
        }
        
        // the content of a script is no markup: go on at its end tag
        var rawEnd = html.IndexOf("</" + name, index + 1, StringComparison.OrdinalIgnoreCase);
        return rawEnd < 0 ? html.Length : rawEnd;
    }
    
    /// <summary>
    /// Reads "name", "name=value", "name='value'" or "name=\"value\"" and gives the place after it
    /// </summary>
    private static int ReadAttribute(string html, int start, Dictionary<string, string> attributes)
    {
        var index = start;
        while (index < html.Length && !char.IsWhiteSpace(html[index]) && html[index] is not ('=' or '>' or '/'))
        {
            index++;
        }
        
        var name = html[start..index].ToLowerInvariant();
        while (index < html.Length && char.IsWhiteSpace(html[index]))
        {
            index++;
        }
        
        var value = string.Empty;
        if (index < html.Length && html[index] == '=')
        {
            index++;
            while (index < html.Length && char.IsWhiteSpace(html[index]))
            {
                index++;
            }
            
            if (index < html.Length && html[index] is '"' or '\'')
            {
                var quote = html[index];
                var valueStart = index + 1;
                var valueEnd = html.IndexOf(quote, valueStart);
                if (valueEnd < 0)
                {
                    valueEnd = html.Length;
                }
                
                value = html[valueStart..valueEnd];
                index = Math.Min(valueEnd + 1, html.Length);
            }
            else
            {
                var valueStart = index;
                while (index < html.Length && !char.IsWhiteSpace(html[index]) && html[index] != '>')
                {
                    index++;
                }
                
                value = html[valueStart..index];
            }
        }
        
        // a name that is empty is a stray "=": its value is read and dropped so the reading goes on
        if (name.Length > 0)
        {
            attributes[name] = value;
        }
        
        return index;
    }
    
    private static int ReadName(string html, int start)
    {
        var index = start;
        while (index < html.Length && (char.IsAsciiLetterOrDigit(html[index]) || html[index] is '-' or ':' or '_'))
        {
            index++;
        }
        
        return index;
    }
}
