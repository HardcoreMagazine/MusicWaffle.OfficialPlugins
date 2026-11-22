using MusicWaffle.OfficialPlugins.AutoTagger.Models;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.AutoTagger.Services;

/// <summary>
/// What the menu item does: for every selected track reads the file name with the templates, asks the web sources for the other
/// tags (when the user allows it), and writes what was found into the file; every tag found replaces the one the file has. A track whose
/// name fits no template is left alone. A track that fails is logged and the others go on; at the end one message tells what was done.
/// One run at a time: a click while another run is working is ignored
/// </summary>
internal sealed class AutoTagActions
{
    private readonly IPluginUI _ui;
    private readonly IPluginLog _log;
    private readonly PluginTexts _texts;
    private readonly TagSettings _settings;
    private readonly NameParser _parser;
    private readonly TagFinder _finder;
    private readonly TagWriter _writer;
    private readonly CancellationToken _shutdown;
    
    private int _busy;
    
    public AutoTagActions(IPluginUI ui, IPluginLog log, PluginTexts texts, TagSettings settings, 
        NameParser parser, TagFinder finder, TagWriter writer, CancellationToken shutdown)
    {
        _ui = ui;
        _log = log;
        _texts = texts;
        _settings = settings;
        _parser = parser;
        _finder = finder;
        _writer = writer;
        _shutdown = shutdown;
    }
    
    /// <summary>
    /// True when the name of at least one of the tracks fits a template
    /// </summary>
    public bool CanRun(IReadOnlyList<TrackInfo> tracks)
    {
        var templates = _settings.GetCustomTemplates();
        return tracks.Any(x => _parser.Parse(GetName(x), templates) != null);
    }
    
    public async Task RunAsync(IReadOnlyList<TrackInfo> tracks)
    {
        if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0)
        {
            return;
        }
        
        TagRunSummary summary;
        try
        {
            summary = await TagAsync(tracks).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
        {
            // the plugin is stopping
            return;
        }
        catch (Exception ex)
        {
            _log.Error("Auto tagger failed", ex);
            return;
        }
        finally
        {
            Interlocked.Exchange(ref _busy, 0);
        }
        
        await _ui.ShowMessageAsync(_texts["Message_Title"], BuildMessage(summary)).ConfigureAwait(false);
    }
    
    private static string GetName(TrackInfo track)
    {
        return Path.GetFileNameWithoutExtension(track.Location);
    }
    
    private async Task<TagRunSummary> TagAsync(IReadOnlyList<TrackInfo> tracks)
    {
        var summary = new TagRunSummary { Total = tracks.Count };
        var templates = _settings.GetCustomTemplates();
        var useWeb = _settings.Web;
        foreach (var track in tracks)
        {
            _shutdown.ThrowIfCancellationRequested();
            try
            {
                var named = _parser.Parse(GetName(track), templates);
                if (named == null)
                {
                    summary.NoTemplate++;
                }
                else
                {
                    // the name is what the user chose to call the file: the web only fills what the name does not say
                    var web = useWeb ? await FindOnWebAsync(track, named, summary).ConfigureAwait(false) : null;
                    if (await _writer.WriteAsync(track, named.Merge(web), _shutdown).ConfigureAwait(false))
                    {
                        summary.Updated++;
                    }
                }
            }
            catch (Exception ex) when (!_shutdown.IsCancellationRequested)
            {
                summary.Failed++;
                _log.Error($"Tags of '{track.Location}' were not written", ex);
            }
        }
        
        return summary;
    }
    
    /// <summary>
    /// The tags of the web sources for the track; null when there are none (counted in the summary and logged) or no source answered (counted in the summary)
    /// </summary>
    private async Task<TagValues?> FindOnWebAsync(TrackInfo track, TagValues named, TagRunSummary summary)
    {
        var query = TagQuery.From(track, named);
        if (query == null)
        {
            // no artist or no title anywhere: there is nothing to look for
            return null;
        }
        
        try
        {
            var found = await _finder.FindAsync(query, _shutdown).ConfigureAwait(false);
            if (found == null)
            {
                summary.WebMissed++;
                _log.Info($"No web source has tags for '{track.Location}'");
            }
            
            return found;
        }
        catch (Exception ex) when (!_shutdown.IsCancellationRequested)
        {
            // the sources logged what went wrong; the tags of the name are still written
            summary.WebFailed++;
            _log.Info($"No web source answered for '{track.Location}': {ex.Message}");
            return null;
        }
    }
    
    private string BuildMessage(TagRunSummary summary)
    {
        var lines = new List<string> { $"{_texts["Message_Updated"]}: {summary.Updated} / {summary.Total}" };
        AddLine(lines, "Message_NoTemplate", summary.NoTemplate);
        AddLine(lines, "Message_WebMissed", summary.WebMissed);
        AddLine(lines, "Message_WebFailed", summary.WebFailed);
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
