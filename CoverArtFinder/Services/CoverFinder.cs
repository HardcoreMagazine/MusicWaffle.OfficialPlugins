using System.Runtime.ExceptionServices;
using MusicWaffle.OfficialPlugins.CoverArtFinder.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// Asks the sources that are switched on one after another. "FindAsync" gives the first picture of the first source that has one.
/// "FindNextAsync" is for the user who is not happy with it: every call gives the next picture (the sources go round and round, and
/// a picture that is the same as the one shown last is skipped). A source that fails is logged and the next one is asked;
/// only when no source answered at all the call throws
/// </summary>
internal sealed class CoverFinder
{
    // pictures one call downloads before it gives up: a source may have candidates that have no picture
    private const int DownloadLimit = 3;
    private const int CycleLimit = 100;
    
    private readonly IReadOnlyList<ICoverProvider> _providers;
    private readonly CoverSettings _settings;
    private readonly IPluginLog _log;
    
    // maps the key of a track to the place where "FindNextAsync" stopped
    private readonly Dictionary<string, CoverCycle> _cycles = [];
    private readonly Lock _gate = new();
    
    /// <param name="providers">In the order they are asked</param>
    public CoverFinder(IReadOnlyList<ICoverProvider> providers, CoverSettings settings, IPluginLog log)
    {
        _providers = providers;
        _settings = settings;
        _log = log;
    }
    
    /// <summary>
    /// Null when the sources that answered have no picture for the track (or no source is switched on). Throws only when sources
    /// were asked and none of them answered
    /// </summary>
    public async Task<CoverImage?> FindAsync(CoverQuery query, CancellationToken cancellationToken)
    {
        Exception? failure = null;
        var answered = false;
        foreach (var provider in _providers.Where(_settings.IsEnabled))
        {
            IReadOnlyList<CoverCandidate> candidates;
            try
            {
                candidates = await provider.FindAsync(query, cancellationToken).ConfigureAwait(false);
                answered = true;
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                failure = ex;
                _log.Error($"Cover source '{provider.Name}' did not answer: {ex.Message}");
                continue;
            }
            
            var downloads = 0;
            foreach (var candidate in candidates)
            {
                if (downloads < DownloadLimit)
                {
                    downloads++;
                    var (image, error) = await TryDownloadAsync(provider, candidate, cancellationToken).ConfigureAwait(false);
                    failure = error ?? failure;
                    if (image != null)
                    {
                        return image;
                    }
                }
            }
            
            _log.Info($"Cover source '{provider.Name}' has no cover for '{query.AlbumArtist} - {GetName(query)}'");
        }
        
        if (!answered && failure != null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
        
        return null;
    }
    
    /// <summary>
    /// The next picture for the track: after the one the last call gave (the first one for a track that was not asked before). The
    /// source is asked again when its candidates are used up, so a track with one picture gives null after that picture was shown.
    /// Null when no source has a picture that differs from the last one. Throws only when sources were asked and none of them answered
    /// </summary>
    public async Task<CoverImage?> FindNextAsync(CoverQuery query, CancellationToken cancellationToken)
    {
        var key = query.GetKey();
        CoverCycle cycle;
        lock (_gate)
        {
            cycle = _cycles.TryGetValue(key, out var known) ? known.Copy() : new CoverCycle();
        }
        
        var enabled = _providers.Select((provider, index) => (provider, index)).Where(x => _settings.IsEnabled(x.provider)).ToList();
        Exception? failure = null;
        var answered = false;
        var asked = 0;
        var downloads = 0;
        CoverImage? found = null;
        while (found == null && enabled.Count > 0 && downloads < DownloadLimit)
        {
            if (cycle.Cursor >= cycle.Candidates.Count)
            {
                // the pictures of this source are used up: the next source is asked (the same one again when there is only one)
                if (asked >= enabled.Count)
                {
                    break;
                }
                
                asked++;
                cycle.Provider = enabled.FirstOrDefault(x => x.index > cycle.Provider, enabled[0]).index;
                cycle.Cursor = 0;
                cycle.Candidates = [];
                try
                {
                    cycle.Candidates = await _providers[cycle.Provider].FindAsync(query, cancellationToken).ConfigureAwait(false);
                    answered = true;
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    failure = ex;
                    _log.Error($"Cover source '{_providers[cycle.Provider].Name}' did not answer: {ex.Message}");
                }
            }
            else
            {
                var candidate = cycle.Candidates[cycle.Cursor++];
                downloads++;
                var (image, error) = await TryDownloadAsync(_providers[cycle.Provider], candidate, cancellationToken).ConfigureAwait(false);
                failure = error ?? failure;
                answered |= error == null;
                
                // the same picture twice (two albums with the same cover) would look as if nothing happened
                if (image != null && image.GetHash() != cycle.LastHash)
                {
                    cycle.LastHash = image.GetHash();
                    found = image;
                }
            }
        }
        
        lock (_gate)
        {
            if (_cycles.Count >= CycleLimit && !_cycles.ContainsKey(key))
            {
                _cycles.Clear();
            }
            _cycles[key] = cycle;
        }
        
        if (found == null && !answered && failure != null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
        
        if (found == null)
        {
            _log.Info($"No more covers for '{query.AlbumArtist} - {GetName(query)}'");
        }
        
        return found;
    }
    
    /// <summary>
    /// The picture, or null with the failure (logged) when the source could not be reached
    /// </summary>
    private async Task<(CoverImage? Image, Exception? Failure)> TryDownloadAsync(ICoverProvider provider, CoverCandidate candidate,
        CancellationToken cancellationToken)
    {
        try
        {
            return (await provider.DownloadAsync(candidate, cancellationToken).ConfigureAwait(false), null);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _log.Error($"Cover source '{provider.Name}' did not give the picture of '{candidate.Urls[0]}': {ex.Message}");
            return (null, ex);
        }
    }
    
    private static string GetName(CoverQuery query)
    {
        return query.Album.Length > 0 ? query.Album : query.Title;
    }
}
