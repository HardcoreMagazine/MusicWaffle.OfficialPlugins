using MusicWaffle.OfficialPlugins.CoverArtFinder.Models;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// The button on the Cover art tab of the track editor. "Find cover" puts a front cover into the editor and does not write the file:
/// the user does it with Apply. It searches with the artist, album artist, album and title as the editor has them now (typed changes
/// included). A second click gives the next cover, and so on round and round (see "CoverFinder.FindNextAsync"). When nothing is
/// found the editor stays as it is and the log says why
/// </summary>
internal sealed class CoverEditorButton
{
    private const string FindID = "cover.find";
    
    private readonly IPluginEditor _editor;
    private readonly IPluginLog _log;
    private readonly PluginTexts _texts;
    private readonly CoverSettings _settings;
    private readonly CoverFinder _finder;
    private readonly CancellationToken _shutdown;
    
    public CoverEditorButton(IPluginEditor editor, IPluginLog log, PluginTexts texts, CoverSettings settings,
        CoverFinder finder, CancellationToken shutdown)
    {
        _editor = editor;
        _log = log;
        _texts = texts;
        _settings = settings;
        _finder = finder;
        _shutdown = shutdown;
    }
    
    /// <summary>
    /// Adds the button (again, when the language changed: its text is fixed)
    /// </summary>
    public void Register()
    {
        _editor.RemoveAction(FindID);
        _editor.AddAction(EditorSlot.CoverArt, new EditorActionDescriptor
        {
            ID = FindID,
            Text = _texts["Editor_FindCover"],
            Execute = FindAsync
        });
    }
    
    private async Task FindAsync(EditorContext editor)
    {
        try
        {
            var session = editor.Session;
            var artist = await session.GetFieldAsync(EditorField.Artist).ConfigureAwait(false) ?? string.Empty;
            var albumArtist = await session.GetFieldAsync(EditorField.AlbumArtist).ConfigureAwait(false) ?? string.Empty;
            var album = await session.GetFieldAsync(EditorField.Album).ConfigureAwait(false) ?? string.Empty;
            var title = await session.GetFieldAsync(EditorField.Title).ConfigureAwait(false) ?? string.Empty;
            
            var query = CoverQuery.From(artist, albumArtist, album, title, editor.Track.Duration, _settings.Size);
            if (query == null)
            {
                _log.Info($"The cover search of '{editor.Track.Location}' needs an artist, and an album or a title");
            }
            else
            {
                var image = await _finder.FindNextAsync(query, _shutdown).ConfigureAwait(false);
                if (image != null)
                {
                    await session.SetPictureAsync(PictureType.Front, image.Data).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
        {
            // the plugin is stopping
        }
        catch (InvalidOperationException ex)
        {
            // the editor moved to another track while the cover was coming: it is not for that track
            _log.Info($"The cover search of '{editor.Track.Location}' was stopped: {ex.Message}");
        }
        catch (Exception ex)
        {
            // no window for a failure: the editor stays as it is
            _log.Error("Cover search failed", ex);
        }
    }
}
