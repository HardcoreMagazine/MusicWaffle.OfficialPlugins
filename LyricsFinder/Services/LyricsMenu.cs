using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.OfficialPlugins.LyricsFinder.Services;

/// <summary>
/// The menu items of the plugin.
/// In the right-click menu of the lyrics pane, what is offered depends on the track:
/// - lyrics in the file, or the track marked as having none: "Delete lyrics and retry search"
/// - no lyrics and no preview: "Find lyrics" and "Mark as having no lyrics"
/// - no lyrics and a preview shown: "Embed into file", "Next provider" and "Mark as having no lyrics"
/// "Lyrics" in the Auto-Tag submenu of a track finds lyrics for a track that has none.
/// With several tracks selected it goes through the ones that have none and are not marked as having none
/// </summary>
internal sealed class LyricsMenu
{
    private readonly IPluginContext _context;
    private readonly PluginTexts _texts;
    private readonly LyricsActions _actions;
    private readonly LyricsPreview _preview;
    private readonly LyricsMarks _marks;
    
    public LyricsMenu(IPluginContext context, PluginTexts texts, LyricsActions actions, LyricsPreview preview, LyricsMarks marks)
    {
        _context = context;
        _texts = texts;
        _actions = actions;
        _preview = preview;
        _marks = marks;
    }
    
    public void Register()
    {
        // a label, not a command: where the lyrics shown come from
        _context.Menu.Add(MenuSlot.Lyrics, new MenuItemDescriptor
        {
            ID = "lyrics.source",
            Text = _texts["Menu_Source"],
            GetText = GetSourceText,
            IsVisible = HasSource,
            IsEnabled = _ => false,
            Execute = _ => Task.CompletedTask
        });
        _context.Menu.Add(MenuSlot.Lyrics, CreateItem("lyrics.find", "Menu_FindLyrics",
            menu => IsWithoutLyrics(menu) && !IsPreviewShown(menu), menu => _actions.FindAsync(menu.Tracks[0])));
        _context.Menu.Add(MenuSlot.Lyrics, CreateItem("lyrics.embed", "Menu_Embed",
            menu => IsWithoutLyrics(menu) && IsPreviewShown(menu), menu => _actions.EmbedAsync(menu.Tracks[0])));
        _context.Menu.Add(MenuSlot.Lyrics, CreateItem("lyrics.next", "Menu_NextProvider",
            menu => IsWithoutLyrics(menu) && IsPreviewShown(menu), menu => _actions.NextAsync(menu.Tracks[0])));
        _context.Menu.Add(MenuSlot.Lyrics, CreateItem("lyrics.mark", "Menu_MarkNoLyrics",
            IsWithoutLyrics, menu => _actions.MarkAsync(menu.Tracks[0].Location)));
        _context.Menu.Add(MenuSlot.Lyrics, CreateItem("lyrics.retry", "Menu_DeleteAndRetry",
            CanRetry, menu => _actions.DeleteAndRetryAsync(menu.Tracks[0])));
        
        // the only item that works with a selection of tracks
        _context.Menu.Add(MenuSlot.TrackAutoTag, CreateItem("lyrics.autotag", "Menu_AutoTagLyrics",
            CanAutoTag, AutoTagAsync, true));
    }
    
    private MenuItemDescriptor CreateItem(string id, string textKey, Func<MenuContext, bool> isVisible, 
        Func<MenuContext, Task> execute, bool allowMultiple = false)
    {
        return new MenuItemDescriptor
        {
            ID = id,
            Text = _texts[textKey],
            GetText = _ => _texts[textKey],
            IsVisible = isVisible,
            Execute = execute,
            AllowMultiple = allowMultiple
        };
    }
    
    /// <summary>
    /// The lyrics come from the file or from the preview
    /// </summary>
    private bool HasSource(MenuContext menu)
    {
        return menu.Tracks.Count == 1 && (menu.Tracks[0].HasLyrics || _preview.Get(menu.Tracks[0].Location) != null);
    }
    
    private string GetSourceText(MenuContext menu)
    {
        var track = menu.Tracks[0];
        var source = track.HasLyrics ? _texts["Menu_SourceFile"] : _preview.Get(track.Location)?.Source ?? string.Empty;
        return $"{_texts["Menu_Source"]}: {source}";
    }
    
    /// <summary>
    /// One track whose file has no lyrics and that the user did not mark as having none
    /// </summary>
    private bool IsWithoutLyrics(MenuContext menu)
    {
        return menu.Tracks.Count == 1 && !menu.Tracks[0].HasLyrics && !_marks.IsMarked(menu.Tracks[0].Location);
    }
    
    private bool IsPreviewShown(MenuContext menu)
    {
        return menu.Tracks.Count == 1 && _preview.Get(menu.Tracks[0].Location) != null;
    }
    
    /// <summary>
    /// One track whose file has lyrics, or that the user marked as having none
    /// </summary>
    private bool CanRetry(MenuContext menu)
    {
        return menu.Tracks.Count == 1 && (menu.Tracks[0].HasLyrics || _marks.IsMarked(menu.Tracks[0].Location));
    }
    
    /// <summary>
    /// One track: its file has no lyrics. Several tracks: at least one of them has none and is not marked as having none
    /// </summary>
    private bool CanAutoTag(MenuContext menu)
    {
        return menu.Tracks.Count switch
        {
            0 => false,
            1 => !menu.Tracks[0].HasLyrics,
            _ => menu.Tracks.Any(x => !x.HasLyrics && !_marks.IsMarked(x.Location))
        };
    }
    
    private Task AutoTagAsync(MenuContext menu)
    {
        return menu.Tracks.Count == 1
            ? _actions.FindAsync(menu.Tracks[0])
            : _actions.FindManyAsync(menu.Tracks);
    }
}
