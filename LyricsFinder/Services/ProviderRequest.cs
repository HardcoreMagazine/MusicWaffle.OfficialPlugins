using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using MusicWaffle.OfficialPlugins.LyricsFinder.Models;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.LyricsFinder.Services;

/// <summary>
/// One web request of a source, ready to run: asks the server, reads the answer (JSON or a page) and gives either the
/// lyrics or, for the search a source needs first, the values it found
/// </summary>
internal sealed partial class ProviderRequest
{
    private const string JsonFormat = "json";
    private const string HtmlFormat = "html";
    
    private readonly RequestConfig _config;
    private readonly bool _isJson;
    private readonly ResultChooser _chooser;
    private readonly IReadOnlyList<ProviderExtractor> _extractors;
    private readonly IReadOnlyList<TextFilter> _filters;
    private readonly IReadOnlyList<TextValidation> _validations;
    
    /// <param name="isLookup">The request is the search that finds the song first: it has to take values and it gives no lyrics</param>
    /// <param name="knownNames">The variables the web address may use</param>
    /// <exception cref="InvalidDataException">The configuration is wrong</exception>
    public ProviderRequest(RequestConfig config, bool isLookup, IReadOnlySet<string> knownNames)
    {
        var format = config.Format.Trim().ToLowerInvariant();
        if (format != JsonFormat && format != HtmlFormat)
        {
            throw new InvalidDataException($"The request '{config.Url}' has the format '{config.Format}'. The formats are: json, html.");
        }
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
        
        _isJson = format == JsonFormat;
        Validate(config, isLookup);
        
        _config = config;
        _chooser = new ResultChooser(config);
        _extractors = config.Extract.Select(x => new ProviderExtractor(x)).ToList();
        _filters = TextFilter.ParseAll(config.Filters);
        _validations = TextValidation.ParseAll(config.Validations);
    }
    
    /// <summary>
    /// The web address of the request for the values of a track
    /// </summary>
    public string GetUrl(IReadOnlyDictionary<string, string> values)
    {
        return UrlTemplate.Render(_config.Url, values);
    }
    
    /// <summary>
    /// The values of "take" for the song that fits the track, null when the server has no song that fits
    /// </summary>
    /// <exception cref="HttpRequestException">The server did not give a usable answer</exception>
    public async Task<Dictionary<string, string>?> LookupAsync(IPluginHTTP http, IReadOnlyDictionary<string, string> headers, 
        IReadOnlyDictionary<string, string> values, LyricsQuery query, CancellationToken cancellationToken)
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
        
        var taken = new Dictionary<string, string>();
        foreach (var pair in _config.Take)
        {
            var value = JsonPath.GetText(item.Value, pair.Value);
            if (value == null)
            {
                return null;
            }
            taken[pair.Key] = value;
        }
        
        return taken;
    }
    
    /// <summary>
    /// Null when the server has no lyrics for the track
    /// </summary>
    /// <exception cref="HttpRequestException">The server did not give a usable answer</exception>
    public async Task<LyricsResult?> FetchAsync(string source, IPluginHTTP http, IReadOnlyDictionary<string, string> headers, 
        IReadOnlyDictionary<string, string> values, LyricsQuery query, CancellationToken cancellationToken)
    {
        var response = await GetAsync(http, headers, values, cancellationToken).ConfigureAwait(false);
        if (response == null)
        {
            return null;
        }
        
        string? plain;
        if (_isJson)
        {
            using var document = ParseJson(response);
            var item = _chooser.Choose(document.RootElement, query);
            if (item == null)
            {
                return null;
            }
            
            plain = Clean(ReadText(item.Value, _config.Plain));
            if (plain == null)
            {
                // only synced lyrics: the text without its timestamps is the plain lyrics. Synced lyrics are never kept
                var synced = Clean(ReadText(item.Value, _config.Synced));
                plain = synced == null ? null : LyricsText.Normalize(LyricsText.StripTimestamps(synced));
            }
        }
        else
        {
            plain = ExtractPlain(Decode(response));
        }
        
        return plain == null ? null : new LyricsResult { Source = source, Plain = plain };
    }
    
    private static void Validate(RequestConfig config, bool isLookup)
    {
        var isJson = config.Format.Trim().Equals(JsonFormat, StringComparison.OrdinalIgnoreCase);
        if (isLookup)
        {
            if (!isJson || config.Take.Count == 0)
            {
                throw new InvalidDataException($"The 'lookup' ('{config.Url}') has to be a json request with 'take'.");
            }
        }
        else
        {
            if (config.Take.Count > 0)
            {
                throw new InvalidDataException($"The request '{config.Url}' has 'take', which only the 'lookup' can have.");
            }
            if (isJson && config.Plain == null && config.Synced == null)
            {
                throw new InvalidDataException($"The json request '{config.Url}' needs 'plain' or 'synced'.");
            }
            if (!isJson && (config.Extract.Count == 0 || config.Plain != null || config.Synced != null || config.Candidates != null))
            {
                throw new InvalidDataException($"The html request '{config.Url}' needs 'extract' and no json settings ('plain', 'synced', 'candidates').");
            }
        }
        if (isJson && config.Extract.Count > 0)
        {
            throw new InvalidDataException($"The json request '{config.Url}' has 'extract', which only html requests use.");
        }
    }
    
    /// <summary>
    /// Null for "not found" (404 or 410), throws for any other answer that is not a success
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
        
        var response = await http.GetAsync(url, merged, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode is 404 or 410)
        {
            return null;
        }
        if (!response.IsSuccess)
        {
            throw new HttpRequestException($"{url} answered {response.StatusCode}{DescribeRefusal(response)}.",
                null, (System.Net.HttpStatusCode)response.StatusCode);
        }
        
        return response;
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
    
    /// <summary>
    /// The text of the answer: in the encoding of the server; when it names none, in the one the page names for itself
    /// ("&lt;meta charset=...&gt;"), otherwise UTF-8
    /// </summary>
    private static string Decode(HTTPResponse response)
    {
        if (!string.IsNullOrWhiteSpace(response.Charset))
        {
            return response.Body;
        }
        
        var head = Encoding.Latin1.GetString(response.Data, 0, Math.Min(response.Data.Length, 2048));
        var match = MetaCharsetRegex().Match(head);
        if (match.Success)
        {
            try
            {
                return Encoding.GetEncoding(match.Groups["name"].Value).GetString(response.Data).TrimStart('\uFEFF');
            }
            catch (ArgumentException)
            {
                // a name this system does not know: UTF-8 is what the web uses
            }
        }
        
        return response.Body;
    }
    
    private string? ExtractPlain(string page)
    {
        foreach (var extractor in _extractors)
        {
            var text = Clean(extractor.Extract(page));
            if (text != null)
            {
                return text;
            }
        }
        
        return null;
    }
    
    private static string? ReadText(JsonElement item, string? path)
    {
        return path == null ? null : JsonPath.GetText(item, path);
    }
    
    /// <summary>
    /// Null when the text is no lyrics: empty, too short or not passing the validations of the request
    /// </summary>
    private string? Clean(string? text)
    {
        if (text == null)
        {
            return null;
        }
        
        var cleaned = LyricsText.Normalize(TextFilter.ApplyAll(_filters, text));
        if (cleaned == null || cleaned.Length < _config.MinLength || !TextValidation.AreAllPassed(_validations, cleaned))
        {
            return null;
        }
        
        return cleaned;
    }
    
    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpaceRegex();
    
    [GeneratedRegex(@"charset\s*=\s*[""']?(?<name>[A-Za-z0-9_\-:.]+)", RegexOptions.IgnoreCase)]
    private static partial Regex MetaCharsetRegex();
}
