using MusicWaffle.OfficialPlugins.AutoTagger.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.AutoTagger.Services;

/// <summary>
/// Reads a file name with the templates of the user, then with the built-in ones: the first template that fits wins. A template
/// of the user that is not usable is logged once and skipped. The built-in templates with a number come first because the others
/// would take the number for an artist: "01 - Title" fits "%artist% - %title%" too
/// </summary>
internal sealed class NameParser
{
    public static readonly IReadOnlyList<string> BuiltInTemplates =
    [
        "%number% - %artist% - %title%",
        "%number%. %artist% - %title%",
        "%number% - %title%",
        "%number%. %title%",
        "%artist% - %title%"
    ];
    
    private readonly IPluginLog _log;
    private readonly IReadOnlyList<NameTemplate> _builtIn;
    
    // maps the text of a user template to the template; null when the text is not usable
    private readonly Dictionary<string, NameTemplate?> _custom = [];
    private readonly Lock _gate = new();
    
    public NameParser(IPluginLog log)
    {
        _log = log;
        _builtIn = BuiltInTemplates.Select(NameTemplate.Parse).ToList();
    }
    
    /// <summary>
    /// The tags in the name, null when the name fits no template
    /// </summary>
    /// <param name="fileName">Without the extension</param>
    /// <param name="customTemplates">The texts of the templates of the user, in the order they are tried</param>
    public TagValues? Parse(string fileName, IEnumerable<string> customTemplates)
    {
        foreach (var text in customTemplates)
        {
            var values = GetCustom(text)?.Read(fileName);
            if (values != null)
            {
                return values;
            }
        }
        
        foreach (var template in _builtIn)
        {
            var values = template.Read(fileName);
            if (values != null)
            {
                return values;
            }
        }
        
        return null;
    }
    
    private NameTemplate? GetCustom(string text)
    {
        lock (_gate)
        {
            if (!_custom.TryGetValue(text, out var template))
            {
                try
                {
                    template = NameTemplate.Parse(text);
                }
                catch (InvalidDataException ex)
                {
                    _log.Error($"Template skipped: {ex.Message}");
                    template = null;
                }
                _custom[text] = template;
            }
            
            return template;
        }
    }
}
