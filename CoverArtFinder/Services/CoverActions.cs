using MusicWaffle.OfficialPlugins.CoverArtFinder.Models;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// What the menu item does: for every selected track that can be looked up (it has an artist, and an album or a title) it reads the
/// front cover of the file; a track that has one is left alone (unless the user chose to replace covers); for the others the sources
/// are asked for a cover and the front cover of the file is written. Tracks of one album share one search. A track that fails is logged
/// and the others go on; at the end one message tells what was done. One run at a time: a click while another run is working is ignored
/// </summary>
internal sealed class CoverActions
{
    // the sources that could not be reached for this many tracks in a row are not asked again in the run
    private const int SourceFailureLimit = 3;
    
    // searches of the run that are remembered (a picture is big): the tracks of one album come together as a rule
    private const int RunCacheLimit = 20;
    
    private readonly IPluginUI _ui;
    private readonly IPluginLog _log;
    private readonly PluginTexts _texts;
    private readonly CoverSettings _settings;
    private readonly CoverFinder _finder;
    private readonly CoverWriter _writer;
    private readonly CancellationToken _shutdown;
    
    private int _busy;
    private int _failuresInRow;
    
    public CoverActions(IPluginUI ui, IPluginLog log, PluginTexts texts, CoverSettings settings,
        CoverFinder finder, CoverWriter writer, CancellationToken shutdown)
    {
        _ui = ui;
        _log = log;
        _texts = texts;
        _settings = settings;
        _finder = finder;
        _writer = writer;
        _shutdown = shutdown;
    }
    
    /// <summary>
    /// True when at least one of the tracks can be looked up
    /// </summary>
    public static bool CanRun(IReadOnlyList<TrackInfo> tracks)
    {
        return tracks.Any(x => CoverQuery.From(x, CoverQuery.SmallSize) != null);
    }
    
    public async Task RunAsync(IReadOnlyList<TrackInfo> tracks)
    {
        if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0)
        {
            return;
        }
        
        CoverRunSummary summary;
        try
        {
            summary = await CoverAsync(tracks).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
        {
            // the plugin is stopping
            return;
        }
        catch (Exception ex)
        {
            _log.Error("Cover art failed", ex);
            return;
        }
        finally
        {
            Interlocked.Exchange(ref _busy, 0);
        }
        
        await _ui.ShowMessageAsync(_texts["Message_Title"], BuildMessage(summary)).ConfigureAwait(false);
    }
    
    /// <summary>
    /// True when the sources could not be reached (no network, a time-out) or are down or too busy (429, 5xx). A refusal of one
    /// request (400...) says nothing about the next track
    /// </summary>
    private static bool IsOutOfReach(Exception exception)
    {
        if (exception is not HttpRequestException http)
        {
            return false;
        }
        
        var status = (int?)http.StatusCode;
        return status is null or 429 or >= 500;
    }
    
    private async Task<CoverRunSummary> CoverAsync(IReadOnlyList<TrackInfo> tracks)
    {
        var summary = new CoverRunSummary { Total = tracks.Count };
        var size = _settings.Size;
        var replace = _settings.Replace;
        var found = new Dictionary<string, CoverImage?>(StringComparer.Ordinal);
        _failuresInRow = 0;
        foreach (var track in tracks)
        {
            _shutdown.ThrowIfCancellationRequested();
            try
            {
                await CoverTrackAsync(track, size, replace, found, summary).ConfigureAwait(false);
            }
            catch (Exception ex) when (!_shutdown.IsCancellationRequested)
            {
                summary.Failed++;
                _log.Error($"The cover of '{track.Location}' was not written", ex);
            }
        }
        
        return summary;
    }
    
    private async Task CoverTrackAsync(TrackInfo track, string size, bool replace, Dictionary<string, CoverImage?> found, CoverRunSummary summary)
    {
        var query = CoverQuery.From(track, size);
        if (query == null)
        {
            summary.NoQuery++;
            return;
        }
        
        var current = await _writer.ReadFrontAsync(track.Location, _shutdown).ConfigureAwait(false);
        if (current != null && !replace)
        {
            summary.HasCover++;
            return;
        }
        
        var image = await FindOnWebAsync(track, query, found, summary).ConfigureAwait(false);
        if (image == null)
        {
            // counted and logged by "FindOnWebAsync"
            return;
        }
        
        if (current != null && current.AsSpan().SequenceEqual(image.Data))
        {
            // the cover the sources give is the one the file has
            summary.HasCover++;
        }
        else
        {
            await _writer.WriteFrontAsync(track.Location, image.Data, _shutdown).ConfigureAwait(false);
            summary.Written++;
        }
    }
    
    /// <summary>
    /// The cover of the sources for the track. Null when:
    /// - the sources answered but have no cover for it (counted in the summary and logged)
    /// - no source answered (counted in the summary)
    /// - the sources could not be reached for several tracks in a row (the track is counted and nothing is asked)
    /// A track of an album that was searched already gets the result of that search
    /// </summary>
    private async Task<CoverImage?> FindOnWebAsync(TrackInfo track, CoverQuery query, Dictionary<string, CoverImage?> found, CoverRunSummary summary)
    {
        var key = query.GetKey();
        if (found.TryGetValue(key, out var known))
        {
            if (known == null)
            {
                summary.NotFound++;
                _log.Info($"No source has a cover for '{track.Location}'");
            }
            
            return known;
        }
        
        if (_failuresInRow >= SourceFailureLimit)
        {
            // asking on would only make the run longer
            summary.SourceFailed++;
            return null;
        }
        
        try
        {
            var image = await _finder.FindAsync(query, _shutdown).ConfigureAwait(false);
            
            // a source that has no cover for the track did answer
            _failuresInRow = 0;
            if (found.Count >= RunCacheLimit)
            {
                found.Clear();
            }
            found[key] = image;
            if (image == null)
            {
                summary.NotFound++;
                _log.Info($"No source has a cover for '{track.Location}'");
            }
            
            return image;
        }
        catch (Exception ex) when (!_shutdown.IsCancellationRequested)
        {
            // the sources logged what went wrong
            summary.SourceFailed++;
            _failuresInRow = IsOutOfReach(ex) ? _failuresInRow + 1 : 0;
            _log.Info($"No source answered for '{track.Location}': {ex.Message}");
            if (_failuresInRow == SourceFailureLimit)
            {
                _log.Info($"No source answered for {SourceFailureLimit} tracks in a row: the rest of the run does not ask them");
            }
            
            return null;
        }
    }
    
    private string BuildMessage(CoverRunSummary summary)
    {
        var lines = new List<string> { $"{_texts["Message_Written"]}: {summary.Written} / {summary.Total}" };
        AddLine(lines, "Message_HasCover", summary.HasCover);
        AddLine(lines, "Message_NoQuery", summary.NoQuery);
        AddLine(lines, "Message_NotFound", summary.NotFound);
        AddLine(lines, "Message_SourceFailed", summary.SourceFailed);
        AddLine(lines, "Message_Failed", summary.Failed);
        return string.Join('\n', lines);
    }
    
    private void AddLine(List<string> lines, string textKey, int count)
    {
        if (count > 0)
        {
            lines.Add($"{_texts[textKey]}: {count}");
        }
    }
}
