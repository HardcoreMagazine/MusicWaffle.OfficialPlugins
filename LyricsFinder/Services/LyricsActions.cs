using MusicWaffle.OfficialPlugins.LyricsFinder.Models;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.OfficialPlugins.LyricsFinder.Services;

/// <summary>
/// What the items of the lyrics menus do: find lyrics and write them into the file, embed the preview into the file, ask the
/// next source, delete the lyrics and search again, mark a track as having no lyrics. One action runs at a time: a click while
/// another one is working is ignored. Nothing is ever shown in a window: a miss and a failure are only logged
/// </summary>
internal sealed class LyricsActions
{
    private readonly IPluginContext _context;
    private readonly LyricsFinder _finder;
    private readonly LyricsWriter _writer;
    private readonly LyricsPreview _preview;
    private readonly LyricsMarks _marks;
    private readonly CancellationToken _shutdown;
    
    private int _busy;
    
    public LyricsActions(IPluginContext context, LyricsFinder finder, LyricsWriter writer, 
        LyricsPreview preview, LyricsMarks marks, CancellationToken shutdown)
    {
        _context = context;
        _finder = finder;
        _writer = writer;
        _preview = preview;
        _marks = marks;
        _shutdown = shutdown;
    }
    
    /// <summary>
    /// Searches and writes what was found into the file
    /// </summary>
    public Task FindAsync(TrackInfo track)
    {
        return RunAsync(() => FindAndWriteAsync(track));
    }
    
    /// <summary>
    /// The same for every track that has no lyrics and is not marked as having none, one after another. A track that fails is logged:
    /// the others go on
    /// </summary>
    public Task FindManyAsync(IReadOnlyList<TrackInfo> tracks)
    {
        return RunAsync(async () =>
        {
            foreach (var track in tracks.Where(x => !x.HasLyrics && !_marks.IsMarked(x.Location)))
            {
                _shutdown.ThrowIfCancellationRequested();
                try
                {
                    await FindAndWriteAsync(track).ConfigureAwait(false);
                }
                catch (Exception ex) when (!_shutdown.IsCancellationRequested)
                {
                    // a timeout of one source is not the end of the others
                    _context.Log.Error($"Lyrics action failed for '{track.Location}'", ex);
                }
            }
        });
    }
    
    /// <summary>
    /// Writes the lyrics of the preview into the file
    /// </summary>
    public Task EmbedAsync(TrackInfo track)
    {
        return RunAsync(async () =>
        {
            var shown = _preview.Get(track.Location);
            if (shown != null && await _preview.IsShownAsync(track.Location).ConfigureAwait(false))
            {
                if (await _writer.WriteAsync(track.Location, shown, _shutdown).ConfigureAwait(false))
                {
                    _marks.Unmark(track.Location);
                }
            }
            
            // the preview is either written now or not there any more
            _preview.Clear(track.Location);
        });
    }
    
    /// <summary>
    /// Shows the lyrics of the next source (the sources go round: A, B, C, D, then A again) that has other lyrics than the preview.
    /// One source is asked; when it has nothing new the next one is asked; when that has nothing new either the click ends and the
    /// next click goes on after them. Every miss is logged, nothing is shown
    /// </summary>
    public Task NextAsync(TrackInfo track)
    {
        return RunAsync(async () =>
        {
            var shown = _preview.Get(track.Location);
            var query = LyricsQuery.From(track);
            if (shown != null && query != null && await _preview.IsShownAsync(track.Location).ConfigureAwait(false))
            {
                var next = await _finder.FindNextAsync(query, shown, _shutdown).ConfigureAwait(false);
                if (next != null)
                {
                    await _preview.ShowAsync(track.Location, next, _shutdown).ConfigureAwait(false);
                }
            }
        });
    }
    
    /// <summary>
    /// Deletes the lyrics of the file, takes the "no lyrics" mark away and searches again from the first source. The result is shown as a preview: the user embeds it, or asks the next source
    /// </summary>
    public Task DeleteAndRetryAsync(TrackInfo track)
    {
        return RunAsync(async () =>
        {
            var query = LyricsQuery.From(track);
            if (query != null)
            {
                await DeleteLyricsAsync(track.Location).ConfigureAwait(false);
                _marks.Unmark(track.Location);
                _finder.Forget(query);
                
                var result = await _finder.FindAsync(query, false, _shutdown).ConfigureAwait(false);
                if (result != null)
                {
                    await _preview.ShowAsync(track.Location, result, _shutdown).ConfigureAwait(false);
                }
            }
        });
    }
    
    /// <summary>
    /// Marks the track and takes the lyrics of the preview, if any, out of the lyrics pane
    /// </summary>
    public async Task MarkAsync(string location)
    {
        _marks.Mark(location);
        try
        {
            await _preview.ClearAsync(location).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _context.Log.Error("The lyrics preview was not cleared", ex);
        }
    }
    
    /// <summary>
    /// True when the file of the track has lyrics, synced or not: the file decides (a preview is not in the file)
    /// </summary>
    public async Task<bool> HasLyricsAsync(string location)
    {
        var details = await _context.Tracks.ReadAsync(location, _shutdown).ConfigureAwait(false);
        return details != null && (!string.IsNullOrWhiteSpace(details.UnsyncedLyrics) || !string.IsNullOrWhiteSpace(details.SyncedLyrics));
    }
    
    private async Task FindAndWriteAsync(TrackInfo track)
    {
        var query = LyricsQuery.From(track);
        if (query != null)
        {
            var result = await _finder.FindAsync(query, false, _shutdown).ConfigureAwait(false);
            if (result != null && await _writer.WriteAsync(track.Location, result, _shutdown).ConfigureAwait(false))
            {
                _marks.Unmark(track.Location);
                _preview.Clear(track.Location);
            }
        }
    }
    
    private async Task RunAsync(Func<Task> work)
    {
        if (Interlocked.CompareExchange(ref _busy, 1, 0) == 0)
        {
            try
            {
                await work().ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
            {
                // the plugin is stopping
            }
            catch (Exception ex)
            {
                // no window for a failure: it is logged, nothing is changed
                _context.Log.Error("Lyrics action failed", ex);
            }
            finally
            {
                Interlocked.Exchange(ref _busy, 0);
            }
        }
    }
    
    /// <summary>
    /// Clears the lyrics of the file when it has any
    /// </summary>
    private async Task DeleteLyricsAsync(string location)
    {
        if (await HasLyricsAsync(location).ConfigureAwait(false))
        {
            await _writer.ClearAsync(location, _shutdown).ConfigureAwait(false);
        }
    }
}
