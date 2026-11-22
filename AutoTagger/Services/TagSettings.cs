using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.AutoTagger.Services;

/// <summary>
/// The settings of the plugin and the page the application shows for them: the web search, three templates for file names and one
/// switch for every source
/// </summary>
internal sealed class TagSettings
{
    public const string WebKey = "web";
    public const int CustomTemplateCount = 3;
    
    public bool Web
    {
        get
        {
            return _settings.Get(WebKey, true);
        }
    }
    
    private const string TemplateKeyPrefix = "template.";
    
    private readonly IPluginSettings _settings;
    private readonly PluginTexts _texts;
    private readonly IReadOnlyList<ITagProvider> _providers;
    private readonly string _providersFolder;
    
    /// <param name="providersFolder">The folder of the user for their own sources: shown in the page</param>
    public TagSettings(IPluginSettings settings, PluginTexts texts, IReadOnlyList<ITagProvider> providers, string providersFolder)
    {
        _settings = settings;
        _texts = texts;
        _providers = providers;
        _providersFolder = providersFolder;
    }
    
    /// <summary>
    /// Gives the application the page (again, when the language changed)
    /// </summary>
    public void ShowPage()
    {
        var items = new List<SettingItem>
        {
            new HeadingSetting { Label = _texts["Settings_Title"] },
            new ToggleSetting
            {
                Key = WebKey,
                Label = _texts["Settings_Web"],
                Description = _texts["Settings_WebHint"],
                Default = true
            },
            new HeadingSetting
            {
                Label = _texts["Settings_Templates"],
                Description = $"{_texts["Settings_TemplatesHint"]} {string.Join("   ", NameParser.BuiltInTemplates)}"
            }
        };
        
        for (var i = 1; i <= CustomTemplateCount; i++)
        {
            items.Add(new TextSetting
            {
                Key = GetTemplateKey(i),
                Label = $"{_texts["Settings_Template"]} {i}",
                Placeholder = NameParser.BuiltInTemplates[^1]
            });
        }
        
        items.Add(new HeadingSetting { Label = _texts["Settings_Sources"], Description = $"{_texts["Settings_SourcesHint"]} {_providersFolder}" });
        foreach (var provider in _providers)
        {
            items.Add(new ToggleSetting
            {
                Key = GetProviderKey(provider),
                Label = provider.Name,
                Description = provider.Description.Length > 0 ? provider.Description : null,
                Default = provider.EnabledByDefault
            });
        }
        
        _settings.SetPage(new SettingsPage { Items = items });
    }
    
    /// <summary>
    /// The templates the user wrote, in the order of the page; an empty box is left out
    /// </summary>
    public IReadOnlyList<string> GetCustomTemplates()
    {
        var templates = new List<string>();
        for (var i = 1; i <= CustomTemplateCount; i++)
        {
            var text = _settings.Get(GetTemplateKey(i), string.Empty).Trim();
            if (text.Length > 0)
            {
                templates.Add(text);
            }
        }
        
        return templates;
    }
    
    public bool IsEnabled(ITagProvider provider)
    {
        return _settings.Get(GetProviderKey(provider), provider.EnabledByDefault);
    }
    
    private static string GetTemplateKey(int number)
    {
        return $"{TemplateKeyPrefix}{number}";
    }
    
    private static string GetProviderKey(ITagProvider provider)
    {
        return $"provider.{provider.ID}";
    }
}
