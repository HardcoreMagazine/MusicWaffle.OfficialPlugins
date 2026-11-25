using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.LyricsFinder.Services;

/// <summary>
/// The settings of the plugin and the page the application shows for them: the automatic preview and one switch for every source
/// </summary>
internal sealed class LyricsSettings
{
    public const string AutoPreviewKey = "autoPreview";
    public const string RemoveSectionTagsKey = "removeSectionTags";

    public bool AutoPreview
    {
        get { return _settings.Get(AutoPreviewKey, true); }
    }

    /// <summary>
    /// Lines that are only a tag in square brackets ("[Chorus]") are left out of the lyrics the sources give
    /// </summary>
    public bool RemoveSectionTags
    {
        get { return _settings.Get(RemoveSectionTagsKey, true); }
    }
    
    private readonly IPluginSettings _settings;
    private readonly PluginTexts _texts;
    private readonly IReadOnlyList<ILyricsProvider> _providers;
    private readonly string _providersFolder;
    
    /// <param name="providersFolder">The folder of the user for their own sources: shown in the page</param>
    public LyricsSettings(IPluginSettings settings, PluginTexts texts, IReadOnlyList<ILyricsProvider> providers, string providersFolder)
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
                Key = AutoPreviewKey,
                Label = _texts["Settings_AutoPreview"],
                Description = _texts["Settings_AutoPreviewHint"],
                Default = true
            },
            new ToggleSetting
            {
                Key = RemoveSectionTagsKey,
                Label = _texts["Settings_RemoveSectionTags"],
                Description = _texts["Settings_RemoveSectionTagsHint"],
                Default = true
            },
            new HeadingSetting { Label = _texts["Settings_Sources"], Description = $"{_texts["Settings_SourcesHint"]} {_providersFolder}" }
        };
        
        foreach (var provider in _providers)
        {
            items.Add(new ToggleSetting
            {
                Key = GetKey(provider),
                Label = provider.Name,
                Description = provider.Description.Length > 0 ? provider.Description : null,
                Default = provider.EnabledByDefault
            });
        }
        
        _settings.SetPage(new SettingsPage { Items = items });
    }
    
    public bool IsEnabled(ILyricsProvider provider)
    {
        return _settings.Get(GetKey(provider), provider.EnabledByDefault);
    }
    
    private static string GetKey(ILyricsProvider provider)
    {
        return $"provider.{provider.ID}";
    }
}
