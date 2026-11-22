using System.Runtime.ExceptionServices;
using MusicWaffle.OfficialPlugins.CoverArtFinder.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// A source of covers described by a provider file: makes the values for the web addresses from the track, then runs the searches
/// one after another until one gives candidates; downloads the picture of a candidate from the first of its addresses that has one
/// </summary>
internal sealed class ConfiguredProvider : ICoverProvider
{
    public string ID { get; }
    public string Name { get; }
    public string Description { get; }
    public int Quality { get; }
    public bool EnabledByDefault { get; }
    
    private readonly SourceClient _searches;
    private readonly SourceClient _pictures;
    private readonly IReadOnlyDictionary<string, string> _sizes;
    private readonly IReadOnlyList<ProviderVariable> _variables;
    private readonly IReadOnlyList<ProviderRequest> _requests;
    
    /// <summary>
    /// Throws InvalidDataException when the file describes something the plugin can not run
    /// </summary>
    public ConfiguredProvider(string id, SourceConfig config, IPluginHTTP http)
    {
        if (config.Requests.Count == 0)
        {
            throw new InvalidDataException("A source needs at least one entry in 'requests'.");
        }
        
        if (config.RequestInterval < 0)
        {
            throw new InvalidDataException("'requestInterval' can not be negative.");
        }
        
        var sizes = ReadSizes(config.Sizes);
        _variables = config.Variables.Select(x => new ProviderVariable(x.Key, x.Value)).ToList();
        var names = ProviderVariable.BuiltInNames
            .Append(ProviderVariable.SizeName)
            .Concat(config.Variables.Keys)
            .ToHashSet(StringComparer.Ordinal);
        _requests = config.Requests.Select(x => new ProviderRequest(x, names)).ToList();
        if (_requests.Any(x => x.UsesSize) && (!sizes.ContainsKey(CoverQuery.SmallSize) || !sizes.ContainsKey(CoverQuery.LargeSize)))
        {
            throw new InvalidDataException($"An address uses {{size}}: 'sizes' needs both '{CoverQuery.SmallSize}' and '{CoverQuery.LargeSize}'.");
        }
        
        ID = id;
        Name = string.IsNullOrWhiteSpace(config.Name) ? id : config.Name.Trim();
        Description = config.Description.Trim();
        Quality = config.Quality;
        EnabledByDefault = config.Enabled;
        _sizes = sizes;
        
        // the pause is for the searches (the server that limits them): the pictures come from other servers, which keep their own pause
        // in the application
        _searches = new SourceClient(http, config.Headers, new RequestPacer(TimeSpan.FromMilliseconds(config.RequestInterval)));
        _pictures = new SourceClient(http, config.Headers, new RequestPacer(TimeSpan.Zero));
    }
    
    public async Task<IReadOnlyList<CoverCandidate>> FindAsync(CoverQuery query, CancellationToken cancellationToken)
    {
        var values = ProviderVariable.CreateValues(_variables, query, _sizes);
        Exception? failure = null;
        var answered = false;
        var asked = new HashSet<string>(StringComparer.Ordinal);
        foreach (var request in _requests)
        {
            // another request for the same address would get the same answer
            if (request.CanRun(values) && asked.Add(request.GetUrl(values)))
            {
                try
                {
                    var candidates = await request.FetchAsync(_searches, values, query, cancellationToken).ConfigureAwait(false);
                    answered = true;
                    if (candidates.Count > 0)
                    {
                        return candidates;
                    }
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    failure = ex;
                }
            }
        }
        
        if (!answered && failure != null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
        
        return [];
    }
    
    public async Task<CoverImage?> DownloadAsync(CoverCandidate candidate, CancellationToken cancellationToken)
    {
        Exception? failure = null;
        var answered = false;
        foreach (var url in candidate.Urls)
        {
            try
            {
                var response = await _pictures.GetAsync(url, null, cancellationToken).ConfigureAwait(false);
                answered = true;
                if (response != null && PictureFormat.IsSupported(response.Data))
                {
                    return new CoverImage { Data = response.Data, Source = Name, Url = response.URL, Label = candidate.Label };
                }
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                // a picture that is too big or a server that is down: the next address (a smaller picture) may still work
                failure = ex;
            }
        }
        
        if (!answered && failure != null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
        
        return null;
    }
    
    /// <summary>
    /// "sizes" of the file with lower case names. Throws InvalidDataException for a name that is not "small" or "large" and for an empty text
    /// </summary>
    private static Dictionary<string, string> ReadSizes(IReadOnlyDictionary<string, string> sizes)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in sizes)
        {
            var name = pair.Key.Trim().ToLowerInvariant();
            if (name != CoverQuery.SmallSize && name != CoverQuery.LargeSize)
            {
                throw new InvalidDataException($"'sizes' has '{pair.Key}'. The sizes are '{CoverQuery.SmallSize}' and '{CoverQuery.LargeSize}'.");
            }
            if (string.IsNullOrWhiteSpace(pair.Value))
            {
                throw new InvalidDataException($"The size '{pair.Key}' is empty.");
            }
            
            result[name] = pair.Value.Trim();
        }
        
        return result;
    }
}
