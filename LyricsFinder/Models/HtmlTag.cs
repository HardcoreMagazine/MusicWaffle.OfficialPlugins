namespace MusicWaffle.OfficialPlugins.LyricsFinder.Models;

/// <summary>
/// A tag found in a page: &lt;div class="x"&gt; or &lt;/div&gt;
/// </summary>
internal sealed class HtmlTag
{
    /// <summary>
    /// In lower case
    /// </summary>
    public required string Name { get; init; }
    
    /// <summary>
    /// True for &lt;/div&gt;
    /// </summary>
    public bool IsEnd { get; init; }
    
    /// <summary>
    /// True for &lt;br/&gt;
    /// </summary>
    public bool IsSelfClosing { get; init; }
    
    /// <summary>
    /// Place of the "&lt;"
    /// </summary>
    public required int Start { get; init; }
    
    /// <summary>
    /// Place after the "&gt;"
    /// </summary>
    public required int End { get; init; }
    
    /// <summary>
    /// Names in lower case
    /// </summary>
    public IReadOnlyDictionary<string, string> Attributes { get; init; } = new Dictionary<string, string>();
}
