using System.Runtime.ExceptionServices;
using MusicWaffle.OfficialPlugins.AutoTagger.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.AutoTagger.Services;

/// <summary>
/// A source of tags described by a provider file: makes the values for the web addresses from the track, then runs the requests
/// one after another until one gives tags
/// </summary>
internal sealed class ConfiguredProvider : ITagProvider
{
    public string ID { get; }
    public string Name { get; }
    public string Description { get; }
    public int Quality { get; }
    public bool EnabledByDefault { get; }
    
    private readonly IPluginHTTP _http;
    private readonly IReadOnlyDictionary<string, string> _headers;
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
        
        _variables = config.Variables.Select(x => new ProviderVariable(x.Key, x.Value)).ToList();
        var names = ProviderVariable.BuiltInNames.Concat(config.Variables.Keys).ToHashSet(StringComparer.Ordinal);
        var pacer = new RequestPacer(TimeSpan.FromMilliseconds(config.RequestInterval));
        _requests = config.Requests.Select(x => new ProviderRequest(x, names, pacer)).ToList();
        
        ID = id;
        Name = string.IsNullOrWhiteSpace(config.Name) ? id : config.Name.Trim();
        Description = config.Description.Trim();
        Quality = config.Quality;
        EnabledByDefault = config.Enabled;
        _http = http;
        _headers = config.Headers;
    }
    
    public async Task<TagValues?> FindAsync(TagQuery query, CancellationToken cancellationToken)
    {
        var values = ProviderVariable.CreateValues(_variables, query);
        TagValues? result = null;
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
                    result = await request.FetchAsync(_http, _headers, values, query, cancellationToken).ConfigureAwait(false);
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
}
