using System.Runtime.ExceptionServices;
using MusicWaffle.OfficialPlugins.LyricsFinder.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.LyricsFinder.Services;

/// <summary>
/// A source of lyrics described by a provider file: makes the values for the web addresses from the track, runs the searches
/// that find the song (when the file has any; the first that finds it wins), then the requests one after another until one gives lyrics
/// </summary>
internal sealed class ConfiguredProvider : ILyricsProvider
{
    public string ID { get; }
    public string Name { get; }
    public string Description { get; }
    public int Quality { get; }
    public bool EnabledByDefault { get; }
    
    private readonly IPluginHTTP _http;
    private readonly IReadOnlyDictionary<string, string> _headers;
    private readonly IReadOnlyList<ProviderVariable> _variables;
    private readonly IReadOnlyList<ProviderRequest> _lookups;
    private readonly IReadOnlyList<ProviderRequest> _requests;
    
    /// <summary>
    /// Throws InvalidDataException when the file describes something the plugin can not run
    /// </summary>
    public ConfiguredProvider(string id, ProviderConfig config, IPluginHTTP http)
    {
        if (config.Requests.Count == 0)
        {
            throw new InvalidDataException("A source needs at least one entry in 'requests'.");
        }
        
        _variables = config.Variables.Select(x => new ProviderVariable(x.Key, x.Value)).ToList();
        var names = ProviderVariable.BuiltInNames.Concat(config.Variables.Keys).ToHashSet(StringComparer.Ordinal);
        _lookups = config.Lookups.Select(x => new ProviderRequest(x, true, names)).ToList();
        if (config.Lookups.Count > 0)
        {
            // the requests use the values that were taken, so every search has to take all of them
            var taken = config.Lookups[0].Take.Keys.ToHashSet(StringComparer.Ordinal);
            if (config.Lookups.Any(x => !taken.SetEquals(x.Take.Keys)))
            {
                throw new InvalidDataException("Every entry of 'lookup' has to 'take' the same values " +
                                               "(the one that finds the song fills the variables of the requests).");
            }
            
            names.UnionWith(taken);
        }
        _requests = config.Requests.Select(x => new ProviderRequest(x, false, names)).ToList();
        
        ID = id;
        Name = string.IsNullOrWhiteSpace(config.Name) ? id : config.Name.Trim();
        Description = config.Description.Trim();
        Quality = config.Quality;
        EnabledByDefault = config.Enabled;
        _http = http;
        _headers = config.Headers;
    }
    
    public async Task<LyricsResult?> FindAsync(LyricsQuery query, CancellationToken cancellationToken)
    {
        var values = ProviderVariable.CreateValues(_variables, query);
        if (_lookups.Count > 0)
        {
            var taken = await FindSongAsync(values, query, cancellationToken).ConfigureAwait(false);
            if (taken == null)
            {
                return null;
            }
            
            foreach (var pair in taken)
            {
                values[pair.Key] = pair.Value;
            }
        }
        
        LyricsResult? result = null;
        Exception? failure = null;
        var answered = false;
        var asked = new HashSet<string>(StringComparer.Ordinal);
        foreach (var request in _requests)
        {
            // another request for the same address (a title that has no brackets to cut off) would get the same answer
            if (result == null && asked.Add(request.GetUrl(values)))
            {
                try
                {
                    result = await request.FetchAsync(Name, _http, _headers, values, query, cancellationToken).ConfigureAwait(false);
                    answered = true;
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    failure = ex;
                }
            }
        }
        
        if (result == null && !answered && failure != null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
        
        return result;
    }
    
    /// <summary>
    /// The values of the first search that finds the song, null when none does. A search that fails is skipped; the failure is
    /// thrown only when no search got an answer
    /// </summary>
    private async Task<Dictionary<string, string>?> FindSongAsync(IReadOnlyDictionary<string, string> values, 
        LyricsQuery query, CancellationToken cancellationToken)
    {
        Exception? failure = null;
        var answered = false;
        foreach (var lookup in _lookups)
        {
            try
            {
                var taken = await lookup.LookupAsync(_http, _headers, values, query, cancellationToken).ConfigureAwait(false);
                answered = true;
                if (taken != null)
                {
                    return taken;
                }
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                failure = ex;
            }
        }
        
        if (!answered && failure != null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
        
        return null;
    }
}
