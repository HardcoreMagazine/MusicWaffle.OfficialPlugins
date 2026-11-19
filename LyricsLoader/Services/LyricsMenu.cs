using MusicWaffle.OfficialPlugins.LyricsLoader.Models;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.OfficialPlugins.LyricsLoader.Services;

/// <summary>
/// "Find lyrics" in the right-click menu of the lyrics pane and in the Auto-tag submenu of a track.
/// Only a track without lyrics shows the item
/// </summary>
internal sealed class LyricsMenu
{
    private const string LyricsPaneID = "lyrics.find";
    private const string AutoTagID = "lyrics.autotag";
    
    private readonly IPluginContext _context;
    private readonly PluginTexts _texts;
    private readonly LyricsFinder _finder;
    private readonly LyricsWriter _writer;
    private readonly LyricsMessages _messages;
    private readonly CancellationToken _shutdown;
    
    public LyricsMenu(IPluginContext context, PluginTexts texts, LyricsFinder finder, LyricsWriter writer, LyricsMessages messages, CancellationToken shutdown)
    {
        _context = context;
        _texts = texts;
        _finder = finder;
        _writer = writer;
        _messages = messages;
        _shutdown = shutdown;
    }
    
    public void Register()
    {
        _context.Menu.Add(MenuSlot.Lyrics, CreateItem(LyricsPaneID, "Menu_FindLyrics"));
        _context.Menu.Add(MenuSlot.TrackAutoTag, CreateItem(AutoTagID, "Menu_AutoTagLyrics"));
    }
    
    private MenuItemDescriptor CreateItem(string id, string textKey)
    {
        return new MenuItemDescriptor
        {
            ID = id,
            Text = _texts[textKey],
            GetText = _ => _texts[textKey],
            IsVisible = menu => menu.Tracks.Count == 1 && !menu.Tracks[0].HasLyrics,
            Execute = menu => menu.Tracks.Count == 1 ? FindAsync(menu.Tracks[0]) : Task.CompletedTask
        };
    }
    
    private async Task FindAsync(TrackInfo track)
    {
        var query = LyricsQuery.From(track);
        if (query == null)
        {
            await _messages.NoTagsAsync().ConfigureAwait(false);
        }
        else
        {
            try
            {
                var result = await _finder.FindAsync(query, false, _shutdown).ConfigureAwait(false);
                if (result == null)
                {
                    await _messages.NotFoundAsync().ConfigureAwait(false);
                }
                else
                {
                    await _writer.WriteAsync(track.Location, result, _shutdown).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
            {
                // the plugin is stopping
            }
            catch (Exception ex)
            {
                await _messages.FailedAsync(ex).ConfigureAwait(false);
            }
        }
    }
}
