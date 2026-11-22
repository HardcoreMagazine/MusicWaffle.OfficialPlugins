using System.Text.Json;
using System.Text.RegularExpressions;
using MusicWaffle.OfficialPlugins.CoverArtFinder.Models;
using MusicWaffle.Plugins.Models;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// One search request of a source, ready to run: asks the server, reads the JSON answer, puts the results in order of how well they fit
/// the track (and chooses the release each is on) and turns the first few into candidates: the addresses of their pictures.
/// A result that lacks a value an address needs is left out
/// </summary>
internal sealed partial class ProviderRequest
{
    private const int MaxCandidates = 5;
    private const string FieldSeparator = ", ";
    
    /// <summary>
    /// True when an address of the request uses "{size}"
    /// </summary>
    public bool UsesSize { get; }
    
    private readonly RequestConfig _config;
    private readonly ResultChooser _chooser;
    private readonly VariantChooser? _variants;
    private readonly IReadOnlyDictionary<string, IReadOnlyList<TextFilter>> _filters;
    
    /// <param name="knownNames">The values the web address may use: the built-in ones, "size" and the variables of the source</param>
    /// <exception cref="InvalidDataException">The configuration is wrong</exception>
    public ProviderRequest(RequestConfig config, IReadOnlySet<string> knownNames)
    {
        if (string.IsNullOrWhiteSpace(config.Url))
        {
            throw new InvalidDataException("A request needs a 'url'.");
        }
        
        foreach (var name in UrlTemplate.GetNames(config.Url))
        {
            if (!knownNames.Contains(name))
            {
                throw new InvalidDataException($"The request '{config.Url}' uses {{{name}}}, which is not a variable.");
            }
        }
        
        foreach (var name in config.Needs)
        {
            if (!knownNames.Contains(name))
            {
                throw new InvalidDataException($"The request '{config.Url}' needs '{name}', which is not a variable.");
            }
        }
        
        if (config.Images.Count == 0)
        {
            throw new InvalidDataException($"The request '{config.Url}' needs at least one entry in 'images'.");
        }
        
        var variantFields = config.Variants?.Fields ?? [];
        var valueNames = config.Fields.Keys.Concat(variantFields.Keys).ToHashSet(StringComparer.Ordinal);
        ValidateNames(config.Fields.Keys, knownNames, "fields");
        ValidateNames(variantFields.Keys, knownNames, "variants.fields");
        foreach (var name in config.Filters.Keys)
        {
            if (!valueNames.Contains(name))
            {
                throw new InvalidDataException($"'filters' has '{name}', which is not in 'fields' or 'variants.fields'.");
            }
        }
        
        var usesSize = UrlTemplate.GetNames(config.Url).Contains(ProviderVariable.SizeName);
        foreach (var image in config.Images)
        {
            foreach (var name in UrlTemplate.GetNames(image))
            {
                if (!knownNames.Contains(name) && !valueNames.Contains(name))
                {
                    throw new InvalidDataException($"The picture address '{image}' uses {{{name}}}, which is not a variable and not in 'fields'.");
                }
                usesSize |= name == ProviderVariable.SizeName;
            }
        }
        
        UsesSize = usesSize;
        _config = config;
        _chooser = new ResultChooser(config);
        _variants = config.Variants == null ? null : new VariantChooser(config.Variants);
        _filters = config.Filters.ToDictionary(x => x.Key, x => TextFilter.ParseAll(x.Value), StringComparer.Ordinal);
    }
    
    /// <summary>
    /// False when a variable the request needs is empty for the track: the request would only search for nothing
    /// </summary>
    public bool CanRun(IReadOnlyDictionary<string, string> values)
    {
        return _config.Needs.All(x => values.TryGetValue(x, out var value) && !string.IsNullOrWhiteSpace(value));
    }
    
    /// <summary>
    /// The web address of the request for the values of a track
    /// </summary>
    public string GetUrl(IReadOnlyDictionary<string, string> values)
    {
        return UrlTemplate.Render(_config.Url, values);
    }
    
    /// <summary>
    /// The candidates for the cover, the best first (at most "MaxCandidates"); empty when the server has no result that fits the track
    /// </summary>
    /// <exception cref="HttpRequestException">The server did not give a usable answer</exception>
    public async Task<IReadOnlyList<CoverCandidate>> FetchAsync(SourceClient client, IReadOnlyDictionary<string, string> values,
        CoverQuery query, CancellationToken cancellationToken)
    {
        var response = await client.GetAsync(GetUrl(values), _config.Headers, cancellationToken).ConfigureAwait(false);
        if (response == null)
        {
            return [];
        }
        
        using var document = ParseJson(response);
        var candidates = new List<CoverCandidate>();
        var known = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in _chooser.Rank(document.RootElement, query))
        {
            // two results that lead to the same picture are one candidate
            if (candidates.Count < MaxCandidates && CreateCandidate(item, values, query) is { } candidate && known.Add(candidate.Urls[0]))
            {
                candidates.Add(candidate);
            }
        }
        
        return candidates;
    }
    
    private static void ValidateNames(IEnumerable<string> names, IReadOnlySet<string> knownNames, string where)
    {
        foreach (var name in names)
        {
            if (!ValueNameRegex().IsMatch(name))
            {
                throw new InvalidDataException($"'{where}' has the name '{name}': a name is letters, digits and '_', and does not start with a digit.");
            }
            if (knownNames.Contains(name))
            {
                throw new InvalidDataException($"'{where}' has the name '{name}', which is a variable already.");
            }
        }
    }
    
    private static JsonDocument ParseJson(HTTPResponse response)
    {
        try
        {
            return JsonDocument.Parse(response.Body, new JsonDocumentOptions { AllowTrailingCommas = true });
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"{response.URL} did not answer with JSON.", ex);
        }
    }
    
    /// <summary>
    /// Null when the result gives no picture address: it has no release, or lacks a value every address needs
    /// </summary>
    private CoverCandidate? CreateCandidate(JsonElement item, IReadOnlyDictionary<string, string> values, CoverQuery query)
    {
        var fields = ReadFields(item, _config.Fields);
        var source = item;
        if (_variants != null)
        {
            if (_variants.Choose(item, query) is not { } variant)
            {
                return null;
            }
            
            // what the release says wins over what the result says
            foreach (var pair in ReadFields(variant, _config.Variants!.Fields))
            {
                fields[pair.Key] = pair.Value;
            }
            source = variant;
        }
        
        var all = new Dictionary<string, string>(values, StringComparer.Ordinal);
        foreach (var pair in fields)
        {
            all[pair.Key] = pair.Value;
        }
        
        var urls = new List<string>();
        foreach (var template in _config.Images)
        {
            if (UrlTemplate.GetNames(template).All(all.ContainsKey))
            {
                var url = UrlTemplate.Render(template, all);
                if (!urls.Contains(url))
                {
                    urls.Add(url);
                }
            }
        }
        
        if (urls.Count == 0)
        {
            return null;
        }
        
        var label = _config.Label == null ? null : JsonPath.GetText(source, _config.Label) ?? JsonPath.GetText(item, _config.Label);
        return new CoverCandidate { Urls = urls, Label = label?.Trim() ?? string.Empty };
    }
    
    private Dictionary<string, string> ReadFields(JsonElement element, IReadOnlyDictionary<string, string> paths)
    {
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in paths)
        {
            var text = ReadField(element, pair.Key, pair.Value);
            if (text != null)
            {
                fields[pair.Key] = text;
            }
        }
        
        return fields;
    }
    
    /// <summary>
    /// The text of one value: the values at the path (joined), changed by the filters of the name. Null when there is none
    /// </summary>
    private string? ReadField(JsonElement element, string name, string path)
    {
        var texts = JsonPath.GetTexts(element, path)
            .Select(x => x.Trim())
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (texts.Count == 0)
        {
            return null;
        }
        
        var text = string.Join(FieldSeparator, texts);
        if (_filters.TryGetValue(name, out var filters))
        {
            text = TextFilter.ApplyAll(filters, text);
        }
        
        text = text.Trim();
        return text.Length > 0 ? text : null;
    }
    
    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex ValueNameRegex();
}
