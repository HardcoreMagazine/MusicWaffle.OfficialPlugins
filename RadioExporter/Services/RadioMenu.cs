using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.RadioExporter.Services;

/// <summary>
/// The menu item of the plugin, in the menu of the progress bar of the player: shown while a radio station is the active item,
/// enabled when the player holds at least a second of it and no save is working
/// </summary>
internal sealed class RadioMenu
{
    private const string ItemID = "radio.save";
    private const double MinSeconds = 1d;
    
    private readonly IPluginMenu _menu;
    private readonly IPluginRadio _radio;
    private readonly PluginTexts _texts;
    private readonly RadioSaver _saver;
    
    public RadioMenu(IPluginMenu menu, IPluginRadio radio, PluginTexts texts, RadioSaver saver)
    {
        _menu = menu;
        _radio = radio;
        _texts = texts;
        _saver = saver;
    }
    
    public void Register()
    {
        _menu.Add(MenuSlot.PlaybackProgress, new MenuItemDescriptor
        {
            ID = ItemID,
            Text = _texts["Menu_Save"],
            GetText = _ => GetText(),
            IsVisible = menu => FindStation(menu) != null,
            IsEnabled = _ => !_saver.IsBusy && _radio.BufferedSeconds >= MinSeconds,
            Execute = menu => SaveAsync(menu)
        });
    }
    
    private static MediaItemInfo? FindStation(MenuContext menu)
    {
        return menu.Items.FirstOrDefault(x => x.Kind == MediaKind.RadioStation);
    }
    
    // the length is what the player holds now; while a save works, how far it is
    private string GetText()
    {
        return _saver.IsBusy
            ? $"{_texts["Menu_Saving"]} {_saver.Percent} %"
            : $"{_texts["Menu_Save"]} ({TimeText.Format(_radio.BufferedSeconds)})";
    }
    
    private Task SaveAsync(MenuContext menu)
    {
        var station = FindStation(menu);
        return station != null ? _saver.SaveAsync(station) : Task.CompletedTask;
    }
}
