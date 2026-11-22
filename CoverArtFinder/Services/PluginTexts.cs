using System.Text.Json;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// The texts of the plugin: flat JSON files "Lang/&lt;code&gt;.json" ("en.json", "de.json", "de-DE.json") next to the plugin.
/// English is always read first, so a key a language does not have shows in English. A key nobody has shows as "[key]"
/// </summary>
internal sealed class PluginTexts
{
    public string this[string key]
    {
        get
        {
            lock (_gate)
            {
                return _texts.TryGetValue(key, out var text) ? text : $"[{key}]";
            }
        }
    }
    
    private const string FallbackLanguage = "en";
    
    private static readonly JsonDocumentOptions JsonOptions = new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };
    
    private readonly string _folder;
    private readonly IPluginLog _log;
    private readonly Lock _gate = new();
    
    private Dictionary<string, string> _texts = [];
    
    public PluginTexts(string pluginFolder, IPluginLog log)
    {
        _folder = pluginFolder;
        _log = log;
    }
    
    /// <summary>
    /// Reads English, then the language ("de"), then the region ("de-DE"): a later file wins
    /// </summary>
    public void Load(string language)
    {
        var texts = Read(FallbackLanguage);
        var neutral = language.Split('-')[0];
        foreach (var code in new[] { neutral, language }.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            foreach (var pair in Read(code))
            {
                texts[pair.Key] = pair.Value;
            }
        }
        
        lock (_gate)
        {
            _texts = texts;
        }
    }
    
    private Dictionary<string, string> Read(string code)
    {
        var result = new Dictionary<string, string>();
        var path = FindFile(code);
        if (path != null)
        {
            try
            {
                using var document = JsonDocument.Parse(File.ReadAllText(path), JsonOptions);
                foreach (var property in document.RootElement.EnumerateObject())
                {
                    if (property.Value.ValueKind == JsonValueKind.String)
                    {
                        result[property.Name] = property.Value.GetString() ?? string.Empty;
                    }
                }
            }
            catch (Exception ex)
            {
                _log.Error($"Texts of '{code}' were not read", ex);
            }
        }
        
        return result;
    }
    
    private string? FindFile(string code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return null;
        }
        
        foreach (var name in new[] { code, code.ToLowerInvariant() })
        {
            var path = Path.Combine(_folder, "Lang", $"{name}.json");
            if (File.Exists(path))
            {
                return path;
            }
        }
        
        return null;
    }
}
