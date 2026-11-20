using System.Text.Json;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.LyricsLoader.Services;

/// <summary>
/// The tracks the user marked as having no lyrics (an instrumental, a track nobody wrote lyrics for): the automatic preview
/// does not look for them. The marks are kept in a file of the data folder of the plugin, so they survive a restart.
/// A mark is true only while the track has no lyrics: "LyricsMarkCleaner" takes it away when the file gets some
/// </summary>
internal sealed class LyricsMarks
{
    private const string FileName = "no-lyrics.json";
    
    private readonly string _path;
    private readonly IPluginLog _log;
    private readonly HashSet<string> _locations = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();
    
    public LyricsMarks(string dataFolder, IPluginLog log)
    {
        _path = Path.Combine(dataFolder, FileName);
        _log = log;
        Load();
    }
    
    public bool IsMarked(string location)
    {
        lock (_gate)
        {
            return _locations.Contains(location);
        }
    }
    
    /// <summary>
    /// The marked tracks (a copy: the marks may change while the caller goes through it)
    /// </summary>
    public string[] GetLocations()
    {
        lock (_gate)
        {
            return [.. _locations];
        }
    }
    
    public void Mark(string location)
    {
        lock (_gate)
        {
            if (_locations.Add(location))
            {
                Save();
            }
        }
    }
    
    public void Unmark(string location)
    {
        lock (_gate)
        {
            if (_locations.Remove(location))
            {
                Save();
            }
        }
    }
    
    private void Load()
    {
        if (File.Exists(_path))
        {
            try
            {
                var locations = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(_path)) ?? [];
                _locations.UnionWith(locations.Where(x => !string.IsNullOrWhiteSpace(x)));
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                _log.Error($"The marks of tracks without lyrics ('{_path}') were not read", ex);
            }
        }
    }
    
    /// <summary>
    /// Call inside the lock. A file that can not be written is logged: the marks of this session still work
    /// </summary>
    private void Save()
    {
        try
        {
            var temp = _path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(_locations.Order(StringComparer.Ordinal).ToList()));
            File.Move(temp, _path, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error($"The marks of tracks without lyrics ('{_path}') were not saved", ex);
        }
    }
}
