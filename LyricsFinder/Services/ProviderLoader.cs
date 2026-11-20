using System.Text.Json;
using System.Text.Json.Serialization;
using MusicWaffle.OfficialPlugins.LyricsLoader.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.LyricsLoader.Services;

/// <summary>
/// Reads the provider files ("*.json") of one or more folders. The name of the file is the ID of the source; when a later folder
/// has a file of the same name it replaces the earlier one (the folder of the user replaces the files that come with the plugin).
/// A file that can not be read or is wrong is written to the log and left out, the others still load
/// </summary>
internal sealed class ProviderLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true
    };
    
    private readonly IPluginHTTP _http;
    private readonly IPluginLog _log;
    
    public ProviderLoader(IPluginHTTP http, IPluginLog log)
    {
        _http = http;
        _log = log;
    }
    
    /// <summary>
    /// The sources, the ones with the higher quality first
    /// </summary>
    public IReadOnlyList<ILyricsProvider> Load(IEnumerable<string> folders)
    {
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var folder in folders)
        {
            if (Directory.Exists(folder))
            {
                foreach (var path in Directory.EnumerateFiles(folder, "*.json"))
                {
                    files[Path.GetFileNameWithoutExtension(path)] = path;
                }
            }
        }
        
        var providers = new List<ILyricsProvider>();
        foreach (var pair in files)
        {
            var provider = TryLoad(pair.Key, pair.Value);
            if (provider != null)
            {
                providers.Add(provider);
            }
        }
        
        return providers
            .OrderByDescending(x => x.Quality)
            .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
    
    private ILyricsProvider? TryLoad(string id, string path)
    {
        try
        {
            var config = JsonSerializer.Deserialize<ProviderConfig>(File.ReadAllText(path), JsonOptions)
                ?? throw new InvalidDataException("The file is empty.");
            return new ConfiguredProvider(id, config, _http);
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or IOException or UnauthorizedAccessException)
        {
            _log.Error($"Lyrics source file '{path}' was not loaded: {ex.Message}", ex);
            return null;
        }
    }
}
