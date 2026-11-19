using MusicWaffle.OfficialPlugins.LyricsLoader.Models;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.OfficialPlugins.LyricsLoader.Services;

/// <summary>
/// When a track without lyrics starts to play, looks for them and shows them in the lyrics pane as a preview:
/// nothing is written into the file (the menu of the pane embeds them). Plain text only: a preview has no timestamps.
/// A track the user marked as having no lyrics is left alone
/// </summary>
internal sealed class LyricsAutoPreview
{
    // skipping through tracks must not ask the servers for every one of them: the track has to play for two seconds
    private const int StartDelayMs = 2000;
    
    private readonly IPluginContext _context;
    private readonly LyricsSettings _settings;
    private readonly LyricsFinder _finder;
    private readonly LyricsPreview _preview;
    private readonly LyricsMarks _marks;
    
    private CancellationTokenSource? _current;
    
    public LyricsAutoPreview(IPluginContext context, LyricsSettings settings, LyricsFinder finder, LyricsPreview preview, LyricsMarks marks)
    {
        _context = context;
        _settings = settings;
        _finder = finder;
        _preview = preview;
        _marks = marks;
    }
    
    public void Start()
    {
        _context.Events.ActiveItemChanged += OnActiveItemChanged;
        
        // the plugin was switched on while something plays
        OnActiveItemChanged(_context.Playback.ActiveItem);
    }
    
    public void Stop()
    {
        _context.Events.ActiveItemChanged -= OnActiveItemChanged;
        Interlocked.Exchange(ref _current, null)?.Cancel();
    }
    
    private void OnActiveItemChanged(MediaItemInfo? item)
    {
        // what was going on belongs to the track before
        Interlocked.Exchange(ref _current, null)?.Cancel();
        
        if (item is { Kind: MediaKind.Track } && _settings.AutoPreview)
        {
            var source = new CancellationTokenSource();
            _current = source;
            _ = Task.Run(() => PreviewAsync(item.Location, source.Token));
        }
    }
    
    private async Task PreviewAsync(string location, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(StartDelayMs, cancellationToken).ConfigureAwait(false);
            
            var track = GetActiveTrack(location);
            var query = track != null && !track.HasLyrics && !_marks.IsMarked(location) ? LyricsQuery.From(track) : null;
            if (query != null)
            {
                var result = await _finder.FindAsync(query, true, cancellationToken).ConfigureAwait(false);
                if (result != null)
                {
                    await _preview.ShowAsync(location, result, cancellationToken).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // another track started, or the plugin is stopping
        }
        catch (Exception ex)
        {
            // a track without a preview is nothing to bother the user with: no network is a normal thing
            _context.Log.Info($"No lyrics preview for '{location}': {ex.Message}");
        }
    }
    
    /// <summary>
    /// The playing track when it is the one at the location, otherwise null (the user skipped)
    /// </summary>
    private TrackInfo? GetActiveTrack(string location)
    {
        var track = _context.Playback.ActiveTrack;
        return track != null && string.Equals(track.Location, location, StringComparison.Ordinal) ? track : null;
    }
}
