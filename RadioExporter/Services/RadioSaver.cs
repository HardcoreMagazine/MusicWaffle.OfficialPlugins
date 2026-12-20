using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.RadioExporter.Services;

/// <summary>
/// What the menu item does: writes everything the player holds of the station into an MP3 file in the folder of the settings.
/// The file has the content as it was at the click: what comes in while it is written is not in it, and the beginning is not dropped meanwhile.
/// The file is written as "name.mp3.part" and gets its name when it is complete, so a save that fails or is cancelled leaves nothing.
/// One save at a time: a click while another save is working is ignored
/// </summary>
internal sealed class RadioSaver
{
    /// <summary>
    /// True while a save is working
    /// </summary>
    public bool IsBusy => Volatile.Read(ref _busy) != 0;
    
    /// <summary>
    /// 0-100: how much of the working save is written
    /// </summary>
    public int Percent => Volatile.Read(ref _percent);
    
    // far above the longest buffer of the application (120 minutes): the application then gives all that it holds
    private const double AllSeconds = 86400d;
    private const string PartExtension = ".part";
    
    private readonly IPluginRadio _radio;
    private readonly IPluginUI _ui;
    private readonly IPluginLog _log;
    private readonly PluginTexts _texts;
    private readonly RadioSettings _settings;
    private readonly CancellationToken _shutdown;
    
    private int _busy;
    private int _percent;
    
    public RadioSaver(IPluginRadio radio, IPluginUI ui, IPluginLog log, PluginTexts texts, RadioSettings settings, CancellationToken shutdown)
    {
        _radio = radio;
        _ui = ui;
        _log = log;
        _texts = texts;
        _settings = settings;
        _shutdown = shutdown;
    }
    
    public async Task SaveAsync(MediaItemInfo station)
    {
        if (Interlocked.CompareExchange(ref _busy, 1, 0) == 0)
        {
            string? message;
            try
            {
                message = await WriteAsync(station).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // the plugin is stopping: nothing is shown
                message = null;
            }
            catch (InvalidOperationException)
            {
                // the application holds less than a second of the station, or the station was stopped after the click
                message = _texts["Message_NothingHeld"];
            }
            catch (Exception ex)
            {
                _log.Error("The buffer was not saved", ex);
                message = $"{_texts["Message_Failed"]}: {ex.Message}";
            }
            finally
            {
                Interlocked.Exchange(ref _busy, 0);
            }
            
            if (message != null)
            {
                await _ui.ShowMessageAsync(_texts["Message_Title"], message).ConfigureAwait(false);
            }
        }
    }
    
    private async Task<string> WriteAsync(MediaItemInfo station)
    {
        var folder = _settings.Folder;
        string message;
        if (Path.IsPathFullyQualified(folder))
        {
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, ClipFileName.Build(station.Title, station.Location, DateTime.Now));
            var clip = await WriteFileAsync(path).ConfigureAwait(false);
            message = $"{_texts["Message_Saved"]}: {Path.GetFileName(path)}\n"
                + $"{_texts["Message_Length"]}: {TimeText.Format(clip.Seconds)}, {clip.BitRate} kbps\n"
                + $"{_texts["Message_Folder"]}: {folder}";
        }
        else
        {
            message = $"{_texts["Message_BadFolder"]}: {folder}";
        }
        
        return message;
    }
    
    private async Task<RadioClipInfo> WriteFileAsync(string path)
    {
        var part = path + PartExtension;
        Volatile.Write(ref _percent, 0);
        RadioClipInfo clip;
        try
        {
            using (var file = new FileStream(part, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                clip = await _radio.GetClipAsync(AllSeconds, file, new Progress<double>(OnProgress), _shutdown).ConfigureAwait(false);
            }
            
            File.Move(part, path);
        }
        catch (Exception)
        {
            DeletePart(part);
            throw;
        }
        
        return clip;
    }
    
    private void OnProgress(double value)
    {
        Volatile.Write(ref _percent, (int)Math.Clamp(Math.Round(value * 100d), 0d, 100d));
    }
    
    private void DeletePart(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex)
        {
            _log.Error($"'{path}' was not deleted", ex);
        }
    }
}
