using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.OfficialPlugins.LyricsFinder.Services;

/// <summary>
/// Keeps the "no lyrics" marks true: a mark ends when the file of the track has lyrics (the user wrote them by hand in the
/// editor, another program did, or they were found). Checked when a track changes and once when the plugin starts, which also
/// takes away the marks that lyrics were written under before. The file decides: "HasLyrics" of a track only says it is
/// worth a look (the application counts a lyrics preview too)
/// </summary>
internal sealed class LyricsMarkCleaner
{
    private readonly IPluginContext _context;
    private readonly LyricsMarks _marks;
    private readonly CancellationToken _shutdown;
    
    public LyricsMarkCleaner(IPluginContext context, LyricsMarks marks, CancellationToken shutdown)
    {
        _context = context;
        _marks = marks;
        _shutdown = shutdown;
    }
    
    public void Start()
    {
        _context.Events.TrackChanged += OnTrackChanged;
        _ = Task.Run(CheckAllAsync);
    }
    
    public void Stop()
    {
        _context.Events.TrackChanged -= OnTrackChanged;
    }
    
    private void OnTrackChanged(TrackInfo track)
    {
        // the handler is quick: it delays the next events of the plugin
        if (track.HasLyrics && _marks.IsMarked(track.Location))
        {
            _ = CheckAsync(track.Location);
        }
    }
    
    private async Task CheckAllAsync()
    {
        foreach (var location in _marks.GetLocations())
        {
            await CheckAsync(location).ConfigureAwait(false);
        }
    }
    
    /// <summary>
    /// Takes the mark away when the file has lyrics. A file that is not there (a drive that is not connected) keeps its mark
    /// </summary>
    private async Task CheckAsync(string location)
    {
        try
        {
            var details = await _context.Tracks.ReadAsync(location, _shutdown).ConfigureAwait(false);
            var hasLyrics = details != null && (!string.IsNullOrWhiteSpace(details.UnsyncedLyrics) || !string.IsNullOrWhiteSpace(details.SyncedLyrics));
            if (hasLyrics)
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
            _context.Log.Error($"The no-lyrics mark of '{location}' was not checked", ex);
        }
    }
}
