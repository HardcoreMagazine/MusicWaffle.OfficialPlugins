using MusicWaffle.OfficialPlugins.LyricsLoader.Models;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.LyricsLoader.Services;

/// <summary>
/// The buttons on the Lyrics tab of the track editor. "Find lyrics" fills the lyrics boxes of the editor and does not write
/// the file: the user does it with Apply. It does nothing when the boxes have text. "Mark as having no lyrics" and
/// "Remove the no-lyrics mark" set and take away the mark the automatic preview respects
/// </summary>
internal sealed class LyricsEditorButton
{
    private const string FindID = "lyrics.find";
    private const string MarkID = "lyrics.mark";
    private const string UnmarkID = "lyrics.unmark";
    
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
    /// Adds the buttons (again, when the language changed: the text of a button is fixed)
    /// </summary>
    public void Register()
    {
        _context.Editor.RemoveAction(FindID);
        _context.Editor.RemoveAction(MarkID);
        _context.Editor.RemoveAction(UnmarkID);
        
        _context.Editor.AddAction(EditorSlot.Lyrics, new EditorActionDescriptor
        {
            ID = FindID,
            Text = _texts["Editor_FindLyrics"],
            IsEnabled = editor => !editor.Track.HasLyrics,
            Execute = FindAsync
        });
        _context.Editor.AddAction(EditorSlot.Lyrics, new EditorActionDescriptor
        {
            ID = MarkID,
            Text = _texts["Editor_MarkNoLyrics"],
            IsVisible = editor => !editor.Track.HasLyrics && !_marks.IsMarked(editor.Track.Location),
            Execute = editor => _actions.MarkAsync(editor.Track.Location)
        });
        _context.Editor.AddAction(EditorSlot.Lyrics, new EditorActionDescriptor
        {
            ID = UnmarkID,
            Text = _texts["Editor_UnmarkNoLyrics"],
            IsVisible = editor => _marks.IsMarked(editor.Track.Location),
            Execute = editor =>
            {
                _marks.Unmark(editor.Track.Location);
                return Task.CompletedTask;
            }
        });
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
                        _marks.Unmark(editor.Track.Location);
                    }
                }
            }
            catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
            {
                // the plugin is stopping
            }
            catch (InvalidOperationException)
            {
                // the editor moved to another track while the lyrics were coming: they are not for that track
                _context.Log.Info("The editor moved on, the found lyrics were dropped");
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
