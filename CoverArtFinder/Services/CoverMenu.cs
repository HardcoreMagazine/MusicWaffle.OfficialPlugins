using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// The menu item of the plugin, in the Auto-tag submenu of a track: it works with one or several tracks and is shown when at least
/// one of them can be looked up (it has an artist, and an album or a title)
/// </summary>
internal sealed class CoverMenu
{
    private const string ItemID = "cover.autotag";
    private const string TextKey = "Menu_AutoTag";
    
    private readonly IPluginMenu _menu;
    private readonly PluginTexts _texts;
    private readonly CoverActions _actions;
    
    public CoverMenu(IPluginMenu menu, PluginTexts texts, CoverActions actions)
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
            IsVisible = menu => CoverActions.CanRun(menu.Tracks),
            Execute = menu => _actions.RunAsync(menu.Tracks),
            AllowMultiple = true
        });
    }
}
