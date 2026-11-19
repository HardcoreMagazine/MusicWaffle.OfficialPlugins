using MusicWaffle.OfficialPlugins.LyricsLoader.Models;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.OfficialPlugins.LyricsLoader.Services;

/// <summary>
/// The lyrics the plugin shows in the lyrics pane of the playing track without writing them into the file. Knows what is
/// shown, so the menu of the pane can offer to embed it into the file or to ask the next source. A preview ends when
/// the track changes, lyrics are written or "ClearAsync" is called
/// </summary>
internal sealed class LyricsPreview
{
    // the lyrics pane may not be ready when the answer comes
    private const int RetryDelayMs = 1500;
    
    private readonly IPluginContext _context;
    private readonly Lock _gate = new();
    
    private string? _location;
    private LyricsResult? _result;
    
    public LyricsPreview(IPluginContext context)
    {
        _context = context;
    }
    
    public void Start()
    {
        _context.Events.ActiveItemChanged += OnActiveItemChanged;
        _context.Events.TrackChanged += OnTrackChanged;
    }
    
    public void Stop()
    {
        _context.Events.ActiveItemChanged -= OnActiveItemChanged;
        _context.Events.TrackChanged -= OnTrackChanged;
        Forget();
    }
    
    /// <summary>
    /// The lyrics the preview of the track shows, null when it shows none. Quick: the menu asks it every time it opens
    /// </summary>
    public LyricsResult? Get(string location)
    {
        lock (_gate)
        {
            return string.Equals(_location, location, StringComparison.Ordinal) ? _result : null;
        }
    }
    
    /// <summary>
    /// Forgets the preview of the track (the lyrics pane keeps showing it, see "ClearAsync")
    /// </summary>
    public void Clear(string location)
    {
        lock (_gate)
        {
            if (string.Equals(_location, location, StringComparison.Ordinal))
            {
                _location = null;
                _result = null;
            }
        }
    }
    
    /// <summary>
    /// Takes the preview of the track out of the lyrics pane: it shows what it shows for a track without lyrics
    /// </summary>
    public async Task ClearAsync(string location)
    {
        Clear(location);
        await _context.Tracks.ClearLyricsPreviewAsync(location).ConfigureAwait(false);
    }
    
    /// <summary>
    /// Asks the application whether the lyrics pane shows the preview of the track now (the user may have edited it, or the track changed)
    /// </summary>
    public Task<bool> IsShownAsync(string location)
    {
        return _context.Tracks.IsLyricsPreviewAsync(location);
    }
    
    /// <summary>
    /// Shows the lyrics in the pane. False when they were not shown: the track is not the playing one any more,
    /// or it has lyrics of its own
    /// </summary>
    public async Task<bool> ShowAsync(string location, LyricsResult result, CancellationToken cancellationToken)
    {
        var text = result.Plain;
        var shown = await _context.Tracks.SetLyricsPreviewAsync(location, text).ConfigureAwait(false);
        if (!shown)
        {
            await Task.Delay(RetryDelayMs, cancellationToken).ConfigureAwait(false);
            if (IsPlaying(location))
            {
                shown = await _context.Tracks.SetLyricsPreviewAsync(location, text).ConfigureAwait(false);
            }
        }
        
        if (shown)
        {
            lock (_gate)
            {
                _location = location;
                _result = result;
            }
        }
        
        return shown;
    }
    
    private void OnActiveItemChanged(MediaItemInfo? item)
    {
        // a preview belongs to the track it was shown for
        lock (_gate)
        {
            if (!string.Equals(_location, item?.Location, StringComparison.Ordinal))
            {
                _location = null;
                _result = null;
            }
        }
    }
    
    private void OnTrackChanged(TrackInfo track)
    {
        // lyrics were written or edited: the preview may be gone. Other changes (play count...) leave it
        var shown = Get(track.Location);
        if (shown != null)
        {
            _ = VerifyAsync(track.Location, shown);
        }
    }
    
    private async Task VerifyAsync(string location, LyricsResult shown)
    {
        try
        {
            if (!await IsShownAsync(location).ConfigureAwait(false))
            {
                lock (_gate)
                {
                    if (ReferenceEquals(_result, shown))
                    {
                        _location = null;
                        _result = null;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _context.Log.Info($"Could not check the lyrics preview of '{location}': {ex.Message}");
        }
    }
    
    private void Forget()
    {
        lock (_gate)
        {
            _location = null;
            _result = null;
        }
    }
    
    private bool IsPlaying(string location)
    {
        var track = _context.Playback.ActiveTrack;
        return track != null && string.Equals(track.Location, location, StringComparison.Ordinal);
    }
}
