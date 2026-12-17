using MusicWaffle.OfficialPlugins.RadioExporter.Services;
using MusicWaffle.Plugins;

namespace MusicWaffle.OfficialPlugins.RadioExporter;

/// <summary>
/// Saves what the player holds of the radio station that plays: one item in the menu of the progress bar. Entry of the plugin:
/// the application creates it, calls "InitializeAsync" and "ShutdownAsync"
/// </summary>
public sealed class RadioExporterPlugin : IPlugin
{
    private readonly CancellationTokenSource _shutdown = new();
    
    private IPluginContext? _context;
    private PluginTexts? _texts;
    private RadioSettings? _settings;
    
    public Task InitializeAsync(IPluginContext context, CancellationToken cancellationToken)
    {
        _context = context;
        
        _texts = new PluginTexts(context.PluginFolder, context.Log);
        _texts.Load(context.Language);
        
        _settings = new RadioSettings(context.Settings, _texts);
        _settings.ShowPage();
        
        var saver = new RadioSaver(context.Radio, context.UI, context.Log, _texts, _settings, _shutdown.Token);
        new RadioMenu(context.Menu, context.Radio, _texts, saver).Register();
        
        context.LanguageChanged += OnLanguageChanged;
        return Task.CompletedTask;
    }
    
    public Task ShutdownAsync()
    {
        if (_context != null)
        {
            _context.LanguageChanged -= OnLanguageChanged;
        }
        
        _shutdown.Cancel();
        return Task.CompletedTask;
    }
    
    private void OnLanguageChanged(string language)
    {
        // the menu item asks for its text every time the menu opens; the page has a fixed text
        _texts?.Load(language);
        _settings?.ShowPage();
    }
}
