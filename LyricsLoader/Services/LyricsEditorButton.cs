using MusicWaffle.OfficialPlugins.LyricsLoader.Models;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.LyricsLoader.Services;

/// <summary>
/// "Find lyrics" on the Lyrics tab of the track editor. It fills the lyrics boxes of the editor and does not write the file:
/// the user does it with Apply. It does nothing when the boxes have text
/// </summary>
internal sealed class LyricsEditorButton
{
    private const string ActionID = "lyrics.find";
    
    private readonly IPluginContext _context;
    private readonly PluginTexts _texts;
    private readonly LyricsFinder _finder;
    private readonly LyricsMessages _messages;
    private readonly CancellationToken _shutdown;
    
    public LyricsEditorButton(IPluginContext context, PluginTexts texts, LyricsFinder finder, LyricsMessages messages, CancellationToken shutdown)
    {
        _context = context;
        _texts = texts;
        _finder = finder;
        _messages = messages;
        _shutdown = shutdown;
    }
    
    /// <summary>
    /// Adds the button (again, when the language changed: the text of a button is fixed)
    /// </summary>
    public void Register()
    {
        _context.Editor.RemoveAction(ActionID);
        _context.Editor.AddAction(EditorSlot.Lyrics, new EditorActionDescriptor
        {
            ID = ActionID,
            Text = _texts["Editor_FindLyrics"],
            IsEnabled = editor => !editor.Track.HasLyrics,
            Execute = FindAsync
        });
    }
    
    private async Task FindAsync(EditorContext editor)
    {
        var query = LyricsQuery.From(editor.Track);
        if (query == null)
        {
            await _messages.NoTagsAsync().ConfigureAwait(false);
        }
        else
        {
            try
            {
                var synced = await editor.Session.GetFieldAsync(EditorField.SyncedLyrics).ConfigureAwait(false);
                var plain = await editor.Session.GetFieldAsync(EditorField.UnsyncedLyrics).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(synced) && string.IsNullOrWhiteSpace(plain))
                {
                    var result = await _finder.FindAsync(query, false, _shutdown).ConfigureAwait(false);
                    if (result == null)
                    {
                        await _messages.NotFoundAsync().ConfigureAwait(false);
                    }
                    else
                    {
                        await FillAsync(editor.Session, result).ConfigureAwait(false);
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
                await _messages.FailedAsync(ex).ConfigureAwait(false);
            }
        }
    }
    
    private static async Task FillAsync(IEditorSession session, LyricsResult result)
    {
        if (result.Plain != null)
        {
            await session.SetFieldAsync(EditorField.UnsyncedLyrics, result.Plain).ConfigureAwait(false);
        }
        if (result.Synced != null)
        {
            await session.SetFieldAsync(EditorField.SyncedLyrics, result.Synced).ConfigureAwait(false);
        }
    }
}
