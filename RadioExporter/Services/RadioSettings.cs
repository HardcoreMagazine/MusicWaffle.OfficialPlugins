using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.RadioExporter.Services;

/// <summary>
/// The one setting of the plugin, the folder the files are saved to, and the page the application shows for it
/// </summary>
internal sealed class RadioSettings
{
    public const string FolderKey = "folder";
    
    /// <summary>
    /// The Music folder of the system plus "MusicWaffle - Recordings" (the folder of the user when the system has no Music folder)
    /// </summary>
    public static string DefaultFolder
    {
        get
        {
            var music = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
            var root = music.Length > 0 ? music : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(root, FolderName);
        }
    }
    
    /// <summary>
    /// The folder the user wrote on the page; the default folder when the box is empty
    /// </summary>
    public string Folder
    {
        get
        {
            var folder = _settings.Get(FolderKey, DefaultFolder).Trim();
            return folder.Length > 0 ? folder : DefaultFolder;
        }
    }
    
    private const string FolderName = "MusicWaffle - Recordings";
    
    private readonly IPluginSettings _settings;
    private readonly PluginTexts _texts;
    
    public RadioSettings(IPluginSettings settings, PluginTexts texts)
    {
        _settings = settings;
        _texts = texts;
    }
    
    /// <summary>
    /// Gives the application the page (again, when the language changed)
    /// </summary>
    public void ShowPage()
    {
        _settings.SetPage(new SettingsPage
        {
            Items =
            [
                new HeadingSetting { Label = _texts["Settings_Title"] },
                new FolderSetting
                {
                    Key = FolderKey,
                    Label = _texts["Settings_Folder"],
                    Description = _texts["Settings_FolderHint"],
                    Default = DefaultFolder,
                    Placeholder = DefaultFolder
                }
            ]
        });
    }
}
