using MusicWaffle.OfficialPlugins.LyricsFinder.Models;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.LyricsFinder.Services;

/// <summary>
/// The controls on the Lyrics tab of the track editor. "Find lyrics" fills the lyrics boxes of the editor and does not write
/// the file: the user does it with Apply. It is enabled for a track without lyrics, marked or not, and does nothing when the
/// boxes have text. The checkbox "Mark as having no lyrics" sets the mark the automatic preview respects, when the editor applies
/// the track (Apply, Previous, Next). The file decides: lyrics that are typed or found and not applied change nothing, and the
/// mark ends when lyrics get into the file (see "LyricsMarkCleaner"). A track with lyrics has the checkbox unchecked and disabled
/// </summary>
internal sealed class LyricsEditorButton
{
    private const string FindID = "lyrics.find";
    private const string MarkID = "lyrics.mark";
    
    private readonly IPluginContext _context;
    private readonly PluginTexts _texts;
    private readonly LyricsFinder _finder;
    private readonly LyricsMarks _marks;
    private readonly LyricsActions _actions;
    private readonly CancellationToken _shutdown;
    
    public LyricsEditorButton(IPluginContext context, PluginTexts texts, LyricsFinder finder, 
        LyricsMarks marks, LyricsActions actions, CancellationToken shutdown)
    {
        _context = context;
        _texts = texts;
        _finder = finder;
        _marks = marks;
        _actions = actions;
        _shutdown = shutdown;
    }
    
    /// <summary>
    /// Adds the button and the checkbox (again, when the language changed: their text is fixed)
    /// </summary>
    public void Register()
    {
        _context.Editor.RemoveAction(FindID);
        _context.Editor.RemoveToggle(MarkID);
        
        _context.Editor.AddAction(EditorSlot.Lyrics, new EditorActionDescriptor
        {
            ID = FindID,
            Text = _texts["Editor_FindLyrics"],
            IsEnabled = editor => !editor.Track.HasLyrics,
            Execute = FindAsync
        });
        _context.Editor.AddToggle(EditorSlot.Lyrics, new EditorToggleDescriptor
        {
            ID = MarkID,
            Text = _texts["Editor_MarkNoLyrics"],
            GetValue = editor => !editor.Track.HasLyrics && _marks.IsMarked(editor.Track.Location),
            IsEnabled = editor => !editor.Track.HasLyrics,
            Apply = ApplyMarkAsync
        });
    }
    
    /// <summary>
    /// The user applied the track with the checkbox changed: checked marks it, unchecked takes the mark away. Lyrics in the file
    /// win: the track is not marked (a mark it has is dropped). Called after the track was written, so the file is read as it is now
    /// </summary>
    private async Task ApplyMarkAsync(EditorContext editor, bool marked)
    {
        var location = editor.Track.Location;
        try
        {
            if (marked && !await _actions.HasLyricsAsync(location).ConfigureAwait(false))
            {
                await _actions.MarkAsync(location).ConfigureAwait(false);
            }
            else
            {
                _marks.Unmark(location);
            }
        }
        catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
        {
            // the plugin is stopping
        }
        catch (Exception ex)
        {
            _context.Log.Error("The no-lyrics mark was not changed", ex);
        }
    }
    
    private async Task FindAsync(EditorContext editor)
    {
        var query = LyricsQuery.From(editor.Track);
        if (query != null)
        {
            try
            {
                var synced = await editor.Session.GetFieldAsync(EditorField.SyncedLyrics).ConfigureAwait(false);
                var plain = await editor.Session.GetFieldAsync(EditorField.UnsyncedLyrics).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(synced) && string.IsNullOrWhiteSpace(plain))
                {
                    var result = await _finder.FindAsync(query, false, _shutdown).ConfigureAwait(false);
                    if (result != null)
                    {
                        await FillAsync(editor.Session, result).ConfigureAwait(false);
                    }
                }
            }
            catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
            {
                // the plugin is stopping
            }
            catch (InvalidOperationException ex)
            {
                // the editor moved to another track while the lyrics were coming: they are not for that track (the log has the reason)
                _context.Log.Info($"The lyrics search for '{editor.Track.Location}' was stopped: {ex.Message}");
            }
            catch (Exception ex)
            {
                // no window for a failure: the track stays a track without lyrics
                _context.Log.Error("Lyrics search failed", ex);
            }
        }
    }
    
    private static Task FillAsync(IEditorSession session, LyricsResult result)
    {
        // the unsynchronized box only: the plugin does not write synced lyrics
        return session.SetFieldAsync(EditorField.UnsyncedLyrics, result.Plain);
    }
}
