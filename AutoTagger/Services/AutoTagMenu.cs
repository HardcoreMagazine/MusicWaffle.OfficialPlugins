using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.AutoTagger.Services;

/// <summary>
/// The menu item of the plugin, in the Auto-tag submenu of a track: it works with one or several tracks and is shown when the name
/// of at least one of them fits a template
/// </summary>
internal sealed class AutoTagMenu
{
    private const string ItemID = "autotag.name";
    private const string TextKey = "Menu_AutoTag";
    
    private readonly IPluginMenu _menu;
    private readonly PluginTexts _texts;
    private readonly AutoTagActions _actions;
    
    public AutoTagMenu(IPluginMenu menu, PluginTexts texts, AutoTagActions actions)
    {
        _menu = menu;
        _texts = texts;
        _actions = actions;
    }
    
    public void Register()
    {
        _menu.Add(MenuSlot.TrackAutoTag, new MenuItemDescriptor
        {
            ID = ItemID,
            Text = _texts[TextKey],
            GetText = _ => _texts[TextKey],
            IsVisible = menu => _actions.CanRun(menu.Tracks),
            Execute = menu => _actions.RunAsync(menu.Tracks),
            AllowMultiple = true
        });
    }
}
