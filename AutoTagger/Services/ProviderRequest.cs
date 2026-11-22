using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using MusicWaffle.OfficialPlugins.AutoTagger.Models;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.AutoTagger.Services;

/// <summary>
/// One web request of a source, ready to run: asks the server, reads the JSON answer, chooses the song (and the release it is on)
/// and gives the tags the request describes. A tag that is empty or is not what it should be (a year that is not four digits,
/// a track number that is not a number) is left out
/// </summary>
internal sealed partial class ProviderRequest
{
    private const string FieldSeparator = ", ";
    private const int MaxAttempts = 3;
    private static readonly TimeSpan DefaultRetryDelay = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan MaxRetryDelay = TimeSpan.FromSeconds(10);
    
    private readonly RequestConfig _config;
    private readonly RequestPacer _pacer;
    private readonly ResultChooser _chooser;
    private readonly VariantChooser? _variants;
    private readonly IReadOnlyDictionary<string, IReadOnlyList<TextFilter>> _filters;
    
    /// <param name="knownNames">The variables the web address may use</param>
    /// <param name="pacer">Shared by the requests of one source: keeps them apart</param>
    /// <exception cref="InvalidDataException">The configuration is wrong</exception>
    public ProviderRequest(RequestConfig config, IReadOnlySet<string> knownNames, RequestPacer pacer)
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
        
        var variantFields = config.Variants?.Fields ?? [];
        if (config.Fields.Count == 0 && variantFields.Count == 0)
        {
            throw new InvalidDataException($"The request '{config.Url}' needs at least one entry in 'fields'.");
        }
        ValidateNames(config.Fields.Keys, "fields");
        ValidateNames(variantFields.Keys, "variants.fields");
        ValidateNames(config.Filters.Keys, "filters");
        
        _config = config;
        _pacer = pacer;
        _chooser = new ResultChooser(config);
        _variants = config.Variants == null ? null : new VariantChooser(config.Variants);
        _filters = config.Filters.ToDictionary(x => x.Key, x => TextFilter.ParseAll(x.Value), StringComparer.OrdinalIgnoreCase);
    }
    
    /// <summary>
    /// The web address of the request for the values of a track
    /// </summary>
    public string GetUrl(IReadOnlyDictionary<string, string> values)
    {
        return UrlTemplate.Render(_config.Url, values);
    }
    
    /// <summary>
    /// Null when the server has no song that fits the track, or the song has none of the tags
    /// </summary>
    /// <exception cref="HttpRequestException">The server did not give a usable answer</exception>
    public async Task<TagValues?> FetchAsync(IPluginHTTP http, IReadOnlyDictionary<string, string> headers, 
        IReadOnlyDictionary<string, string> values, TagQuery query, CancellationToken cancellationToken)
    {
        var response = await GetAsync(http, headers, values, cancellationToken).ConfigureAwait(false);
        if (response == null)
        {
            return null;
        }
        
        using var document = ParseJson(response);
        var item = _chooser.Choose(document.RootElement, query);
        if (item == null)
        {
            return null;
        }
        
        var fields = ReadFields(item.Value, _config.Fields);
        if (_variants != null && _variants.Choose(item.Value, query) is { } variant)
        {
            // what the release says wins over what the song says
            foreach (var pair in ReadFields(variant, _config.Variants!.Fields))
            {
                fields[pair.Key] = pair.Value;
            }
        }
        
        var tags = TagValues.FromFields(fields);
        return tags.IsEmpty ? null : tags;
    }
    
    private static void ValidateNames(IEnumerable<string> names, string where)
    {
        foreach (var name in names)
        {
            if (!TagValues.FieldNames.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidDataException($"'{where}' has the tag '{name}'. The tags are: {string.Join(", ", TagValues.FieldNames)}.");
            }
        }
    }
    
    /// <summary>
    /// Null for "not found" (404 or 410). 429 and 503 mean "not now", not "never": the request is sent again after a pause
    /// (twice at most, and only when the server does not ask for too long a wait). Throws for any other answer that is not a success
    /// </summary>
    private async Task<HTTPResponse?> GetAsync(IPluginHTTP http, IReadOnlyDictionary<string, string> headers, 
        IReadOnlyDictionary<string, string> values, CancellationToken cancellationToken)
    {
        var url = GetUrl(values);
        var merged = new Dictionary<string, string>(headers, StringComparer.OrdinalIgnoreCase);
        foreach (var pair in _config.Headers)
        {
            merged[pair.Key] = pair.Value;
        }
        
        var attempt = 0;
        while (true)
        {
            attempt++;
            await _pacer.WaitAsync(cancellationToken).ConfigureAwait(false);
            var response = await http.GetAsync(url, merged, cancellationToken).ConfigureAwait(false);
            if (response.StatusCode is 404 or 410)
            {
                return null;
            }
            if (response.IsSuccess)
            {
                return response;
            }
            
            TimeSpan? delay = null;
            if (response.StatusCode is 429 or 503 && attempt < MaxAttempts)
            {
                delay = GetRetryDelay(response);
            }
            
            if (delay == null)
            {
                var tries = attempt > 1 ? $" (tried {attempt} times)" : string.Empty;
                throw new HttpRequestException($"{url} answered {response.StatusCode}{tries}{DescribeRefusal(response)}.",
                    null, (System.Net.HttpStatusCode)response.StatusCode);
            }
            
            await Task.Delay(delay.Value, cancellationToken).ConfigureAwait(false);
        }
    }
    
    /// <summary>
    /// The pause the server asks for ("Retry-After" in seconds, a date is not used), 2 seconds when it does not say.
    /// Null when it asks for more than a run can wait
    /// </summary>
    private static TimeSpan? GetRetryDelay(HTTPResponse response)
    {
        var delay = DefaultRetryDelay;
        var header = response.Headers.FirstOrDefault(x => x.Key.Equals("retry-after", StringComparison.OrdinalIgnoreCase));
        if (header.Key != null && double.TryParse(header.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) && seconds >= 0d)
        {
            delay = TimeSpan.FromSeconds(seconds);
        }
        
        return delay <= MaxRetryDelay ? delay : null;
    }
    
    /// <summary>
    /// For the log: the headers that tell who answered and the beginning of the page, so a block by a firewall can be told from a missing page
    /// </summary>
    private static string DescribeRefusal(HTTPResponse response)
    {
        var details = new List<string>();
        foreach (var name in new[] { "server", "cf-mitigated", "cf-ray", "content-type" })
        {
            var header = response.Headers.FirstOrDefault(x => x.Key.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (header.Key != null)
            {
                details.Add($"{name}: {header.Value}");
            }
        }
        
        var body = string.Empty;
        if (response.Data.Length > 0 && response.ContentType.StartsWith("text/", StringComparison.OrdinalIgnoreCase))
        {
            body = WhiteSpaceRegex().Replace(response.Body[..Math.Min(response.Body.Length, 600)], " ").Trim();
            body = body.Length > 200 ? body[..200] : body;
        }
        if (body.Length > 0)
        {
            details.Add($"page: {body}");
        }
        
        return details.Count > 0 ? $" ({string.Join("; ", details)})" : string.Empty;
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
    
    private Dictionary<string, string> ReadFields(JsonElement element, IReadOnlyDictionary<string, string> paths)
    {
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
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
    /// The text of one tag: the values at the path (joined), changed by the filters of the tag. Null when there is none or it is not valid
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
        return text.Length > 0 && IsValid(name, text) ? text : null;
    }
    
    private static bool IsValid(string name, string text)
    {
        return name.ToLowerInvariant() switch
        {
            "year" => YearRegex().IsMatch(text),
            "number" or "numberoftotal" => NumberRegex().IsMatch(text),
            _ => true
        };
    }
    
    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpaceRegex();
    
    [GeneratedRegex(@"^\d{4}$")]
    private static partial Regex YearRegex();
    
    [GeneratedRegex(@"^\d{1,4}$")]
    private static partial Regex NumberRegex();
}
