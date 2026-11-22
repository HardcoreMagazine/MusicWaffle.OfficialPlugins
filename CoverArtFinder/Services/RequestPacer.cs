namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// Keeps the requests to one source apart: the next one waits until the interval since the last one has passed, whoever asks.
/// A source that limits the requests (MusicBrainz: about one per second) answers with 503 when it is asked faster
/// </summary>
internal sealed class RequestPacer
{
    private readonly long _interval;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private long _next;
    
    /// <param name="interval">Zero: no pause</param>
    public RequestPacer(TimeSpan interval)
    {
        _interval = (long)interval.TotalMilliseconds;
    }
    
    /// <summary>
    /// Returns when the caller may send its request
    /// </summary>
    public async Task WaitAsync(CancellationToken cancellationToken)
    {
        if (_interval <= 0)
        {
            return;
        }
        
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var wait = _next - Environment.TickCount64;
            if (wait > 0)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(wait), cancellationToken).ConfigureAwait(false);
            }
            
            _next = Environment.TickCount64 + _interval;
        }
        finally
        {
            _gate.Release();
        }
    }
}
