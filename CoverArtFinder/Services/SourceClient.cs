using System.Globalization;
using System.Text.RegularExpressions;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// Asks the server of a source: keeps its requests apart ("RequestPacer"), sends the headers of the source and tries again when the
/// server is busy. The searches and the pictures of one source use one each: the pause is for the searches
/// </summary>
internal sealed partial class SourceClient
{
    private const int MaxAttempts = 3;
    private static readonly TimeSpan DefaultRetryDelay = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan MaxRetryDelay = TimeSpan.FromSeconds(10);
    
    private readonly IPluginHTTP _http;
    private readonly IReadOnlyDictionary<string, string> _headers;
    private readonly RequestPacer _pacer;
    
    /// <param name="headers">Sent with every request ("User-Agent" replaces the default one)</param>
    /// <param name="pacer">Shared by the requests of this client: keeps them apart</param>
    public SourceClient(IPluginHTTP http, IReadOnlyDictionary<string, string> headers, RequestPacer pacer)
    {
        _http = http;
        _headers = headers;
        _pacer = pacer;
    }
    
    /// <summary>
    /// Null for "not found" (404 or 410). 429 and 503 mean "not now", not "never": the request is sent again after a pause
    /// (twice at most, and only when the server does not ask for too long a wait). Throws for any other answer that is not a success
    /// </summary>
    /// <param name="extraHeaders">Added to the headers of the client for this request; null: none</param>
    /// <exception cref="HttpRequestException">The server did not give a usable answer</exception>
    public async Task<HTTPResponse?> GetAsync(string url, IReadOnlyDictionary<string, string>? extraHeaders, CancellationToken cancellationToken)
    {
        var merged = new Dictionary<string, string>(_headers, StringComparer.OrdinalIgnoreCase);
        if (extraHeaders != null)
        {
            foreach (var pair in extraHeaders)
            {
                merged[pair.Key] = pair.Value;
            }
        }
        
        var attempt = 0;
        while (true)
        {
            attempt++;
            await _pacer.WaitAsync(cancellationToken).ConfigureAwait(false);
            var response = await _http.GetAsync(url, merged, cancellationToken).ConfigureAwait(false);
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
    
    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpaceRegex();
}
