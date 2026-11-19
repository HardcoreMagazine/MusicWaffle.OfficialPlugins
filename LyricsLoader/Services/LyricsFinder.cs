using System.Runtime.ExceptionServices;
using MusicWaffle.OfficialPlugins.LyricsLoader.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.LyricsLoader.Services;

/// <summary>
/// Asks the sources that are switched on one after another, the first one that has lyrics wins. Remembers what it found
/// (and, for the automatic preview, what it did not find), so the same track is not asked for again and again
/// </summary>
internal sealed class LyricsFinder
{
    private const int CacheLimit = 100;
    
    private readonly IReadOnlyList<ILyricsProvider> _providers;
    private readonly LyricsSettings _settings;
    private readonly IPluginLog _log;
    private readonly Dictionary<string, LyricsResult> _found = [];
    private readonly HashSet<string> _missed = [];
    private readonly Lock _gate = new();
    
    /// <param name="providers">In the order they are asked</param>
    public LyricsFinder(IReadOnlyList<ILyricsProvider> providers, LyricsSettings settings, IPluginLog log)
    {
        _providers = providers;
        _settings = settings;
        _log = log;
    }
    
    /// <summary>
    /// Null when the sources that answered have no lyrics for the track (or no source is switched on). Throws only when
    /// no source answered at all. A known miss is skipped when "useKnownMisses" is set (the automatic preview): a click
    /// of the user always asks again
    /// </summary>
    public async Task<LyricsResult?> FindAsync(LyricsQuery query, bool useKnownMisses, CancellationToken cancellationToken)
    {
        var key = query.GetKey();
        lock (_gate)
        {
            if (_found.TryGetValue(key, out var known))
            {
                return known;
            }
            if (useKnownMisses && _missed.Contains(key))
            {
                return null;
            }
        }
        
        LyricsResult? result = null;
        Exception? failure = null;
        var answered = false;
        foreach (var provider in _providers)
        {
            if (result == null && _settings.IsEnabled(provider))
            {
                try
                {
                    result = await provider.FindAsync(query, cancellationToken).ConfigureAwait(false);
                    answered = true;
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    failure = ex;
                    _log.Info($"Lyrics source '{provider.Name}' did not answer: {ex.Message}");
                }
            }
        }
        
        if (result == null && !answered && failure != null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
        
        lock (_gate)
        {
            if (result != null)
            {
                if (_found.Count >= CacheLimit)
                {
                    _found.Clear();
                }
                _found[key] = result;
            }
            else
            {
                // a miss is only a miss when somebody was asked
                if (answered)
                {
                    if (_missed.Count >= CacheLimit)
                    {
                        _missed.Clear();
                    }
                    _missed.Add(key);
                }
            }
        }
        
        return result;
    }
}
