using System.Runtime.ExceptionServices;
using MusicWaffle.OfficialPlugins.LyricsFinder.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.LyricsFinder.Services;

/// <summary>
/// Asks the sources that are switched on one after another, the first one that has lyrics wins. Remembers what it found
/// (and, for the automatic preview, what it did not find), so the same track is not asked for again and again.
/// "FindNextAsync" goes on with the sources after the one that gave the lyrics the user already has (round and round), at most two
/// per call: when the second has no lyrics either it stops, the next call continues after them
/// </summary>
internal sealed class LyricsFinder
{
    private const int CacheLimit = 100;
    private const int NextSourceLimit = 2;
    
    private readonly IReadOnlyList<ILyricsProvider> _providers;
    private readonly LyricsSettings _settings;
    private readonly IPluginLog _log;
    
    // maps the key of a track to what was found and the place of the source in "_providers"
    private readonly Dictionary<string, (LyricsResult Result, int Index)> _found = [];
    private readonly HashSet<string> _missed = [];
    
    // maps the key of a track to the lyrics the user has and the place of the source where the next call of "FindNextAsync" goes on
    private readonly Dictionary<string, (LyricsResult Current, int Next)> _resume = [];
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
                return known.Result;
            }
            if (useKnownMisses && _missed.Contains(key))
            {
                return null;
            }
        }
        
        var search = await SearchAsync(query, cancellationToken).ConfigureAwait(false);
        lock (_gate)
        {
            if (search.Result != null)
            {
                _resume.Remove(key);
                Remember(key, search.Result, search.Index);
            }
            else
            {
                // a miss is only a miss when somebody was asked
                if (search.Answered)
                {
                    if (_missed.Count >= CacheLimit)
                    {
                        _missed.Clear();
                    }
                    _missed.Add(key);
                }
            }
        }
        
        if (search.Result == null && !search.Answered && search.Failure != null)
        {
            ExceptionDispatchInfo.Capture(search.Failure).Throw();
        }
        
        return search.Result;
    }
    
    /// <summary>
    /// The lyrics of the next source after the one that gave "current" (or after the ones the last call stopped at). The sources go
    /// round: after the last one comes the first. One source is asked; when it has no lyrics (or fails: it is logged) the next one is
    /// asked; when that has none either the call ends with null and the next call goes on after the two. A source whose text is the
    /// same as "current" still counts: the user sees which sources have the lyrics. A failing source never throws
    /// </summary>
    public async Task<LyricsResult?> FindNextAsync(LyricsQuery query, LyricsResult current, CancellationToken cancellationToken)
    {
        var key = query.GetKey();
        var currentIndex = -1;
        var start = -1;
        lock (_gate)
        {
            if (_found.TryGetValue(key, out var known) && ReferenceEquals(known.Result, current))
            {
                currentIndex = known.Index;
            }
            if (_resume.TryGetValue(key, out var resume) && ReferenceEquals(resume.Current, current))
            {
                start = resume.Next;
            }
        }
        if (currentIndex < 0)
        {
            currentIndex = IndexOfSource(current.Source);
        }
        if (start < 0)
        {
            start = currentIndex + 1;
        }
        
        LyricsResult? result = null;
        var index = -1;
        var asked = 0;
        var position = start;
        for (var step = 0; step < _providers.Count && asked < NextSourceLimit && result == null; step++)
        {
            var i = position % _providers.Count;
            position = i + 1;
            
            // the source of the lyrics the user has would only give the same text again
            var provider = _providers[i];
            if (i != currentIndex && _settings.IsEnabled(provider))
            {
                asked++;
                result = await AskNextAsync(provider, query, cancellationToken).ConfigureAwait(false);
                index = result == null ? -1 : i;
            }
        }
        
        lock (_gate)
        {
            if (result != null)
            {
                _resume.Remove(key);
                Remember(key, result, index);
            }
            else
            {
                if (_resume.Count >= CacheLimit && !_resume.ContainsKey(key))
                {
                    _resume.Clear();
                }
                _resume[key] = (current, _providers.Count > 0 ? position % _providers.Count : 0);
            }
        }
        
        return result;
    }
    
    /// <summary>
    /// Drops what is known about the track: the next "FindAsync" asks the sources again
    /// </summary>
    public void Forget(LyricsQuery query)
    {
        var key = query.GetKey();
        lock (_gate)
        {
            _found.Remove(key);
            _missed.Remove(key);
            _resume.Remove(key);
        }
    }
    
    /// <summary>
    /// Asks the enabled sources from the first on, the first one that has lyrics wins
    /// </summary>
    private async Task<LyricsSearchOutcome> SearchAsync(LyricsQuery query, CancellationToken cancellationToken)
    {
        LyricsResult? result = null;
        var index = -1;
        Exception? failure = null;
        var answered = false;
        for (var i = 0; i < _providers.Count && result == null; i++)
        {
            var provider = _providers[i];
            if (_settings.IsEnabled(provider))
            {
                try
                {
                    var found = Prepare(await provider.FindAsync(query, cancellationToken).ConfigureAwait(false));
                    answered = true;
                    if (found == null)
                    {
                        LogMiss(provider, query);
                    }
                    else
                    {
                        result = found;
                        index = i;
                    }
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    failure = ex;
                    _log.Error($"Lyrics source '{provider.Name}' did not answer: {ex.Message}");
                }
            }
        }
        
        return new LyricsSearchOutcome
        {
            Result = result,
            Index = index,
            Answered = answered,
            Failure = failure
        };
    }
    
    /// <summary>
    /// Asks one source for the "next" lyrics: null (and a line in the log) when it has none or fails
    /// </summary>
    private async Task<LyricsResult?> AskNextAsync(ILyricsProvider provider, LyricsQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var found = Prepare(await provider.FindAsync(query, cancellationToken).ConfigureAwait(false));
            if (found != null)
            {
                return found;
            }
            
            LogMiss(provider, query);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _log.Error($"Lyrics source '{provider.Name}' did not answer: {ex.Message}");
        }
        
        return null;
    }
    
    /// <summary>
    /// The lyrics as the user wants them: without the section tags when that is switched on. Null when nothing is left
    /// </summary>
    private LyricsResult? Prepare(LyricsResult? found)
    {
        if (found == null || !_settings.RemoveSectionTags)
        {
            return found;
        }

        var plain = LyricsText.StripSectionTags(found.Plain);
        return plain == null ? null : new LyricsResult { Source = found.Source, Plain = plain };
    }

    private void LogMiss(ILyricsProvider provider, LyricsQuery query)
    {
        _log.Info($"Lyrics source '{provider.Name}' has no lyrics for '{query.Artist} - {query.Title}'");
    }
    
    private int IndexOfSource(string name)
    {
        for (var i = 0; i < _providers.Count; i++)
        {
            if (string.Equals(_providers[i].Name, name, StringComparison.Ordinal))
            {
                return i;
            }
        }
        
        return -1;
    }
    
    /// <summary>
    /// Call inside the lock
    /// </summary>
    private void Remember(string key, LyricsResult result, int index)
    {
        if (_found.Count >= CacheLimit && !_found.ContainsKey(key))
        {
            _found.Clear();
        }
        _found[key] = (result, index);
    }
}
