using MusicWaffle.OfficialPlugins.CoverArtFinder.Models;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// The settings of the plugin and the page the application shows for them: the size of the cover, whether covers the tracks have are
/// replaced, and one switch for every source
/// </summary>
internal sealed class CoverSettings
{
    public const string SizeKey = "size";
    public const string ReplaceKey = "replace";
    
    /// <summary>
    /// "small" or "large" (see "CoverQuery"); large until the user chooses otherwise
    /// </summary>
    public string Size
    {
        get
        {
            return _settings.Get(SizeKey, CoverQuery.LargeSize) == CoverQuery.SmallSize 
                ? CoverQuery.SmallSize 
                : CoverQuery.LargeSize;
        }
    }
    
    /// <summary>
    /// True: the Auto-tag item puts a new front cover over the one a track has. Off until the user switches it on
    /// </summary>
    public bool Replace
    {
        get
        {
            return _settings.Get(ReplaceKey, false);
        }
    }
    
    private readonly IPluginSettings _settings;
    private readonly PluginTexts _texts;
    private readonly IReadOnlyList<ICoverProvider> _providers;
    private readonly string _providersFolder;
    
    /// <param name="providersFolder">The folder of the user for their own sources: shown in the page</param>
    public CoverSettings(IPluginSettings settings, PluginTexts texts, IReadOnlyList<ICoverProvider> providers, string providersFolder)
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
            new ChoiceSetting
            {
                Key = SizeKey,
                Label = _texts["Settings_Size"],
                Description = _texts["Settings_SizeHint"],
                Default = CoverQuery.LargeSize,
                Choices =
                [
                    new SettingChoice { Value = CoverQuery.SmallSize, Label = _texts["Settings_SizeSmall"] },
                    new SettingChoice { Value = CoverQuery.LargeSize, Label = _texts["Settings_SizeLarge"] }
                ]
            },
            new ToggleSetting
            {
                Key = ReplaceKey,
                Label = _texts["Settings_Replace"],
                Description = _texts["Settings_ReplaceHint"],
                Default = false
            },
            new HeadingSetting { Label = _texts["Settings_Sources"], Description = $"{_texts["Settings_SourcesHint"]} {_providersFolder}" }
        };
        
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
    
    public bool IsEnabled(ICoverProvider provider)
    {
        return _settings.Get(GetProviderKey(provider), provider.EnabledByDefault);
    }
    
    private static string GetProviderKey(ICoverProvider provider)
    {
        return $"provider.{provider.ID}";
    }
}
