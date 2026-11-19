using MusicWaffle.OfficialPlugins.LyricsLoader.Services;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.LyricsLoader;

/// <summary>
/// Finds lyrics for tracks that have none. Entry of the plugin: the application creates it, calls "InitializeAsync" and "ShutdownAsync"
/// </summary>
public sealed class LyricsPlugin : IPlugin
{
    private const string ProvidersFolderName = "Providers";
    
    private readonly CancellationTokenSource _shutdown = new();
    
    private IPluginContext? _context;
    private PluginTexts? _texts;
    private LyricsSettings? _settings;
    private LyricsEditorButton? _editorButton;
    private LyricsAutoPreview? _autoPreview;
    
    public Task InitializeAsync(IPluginContext context, CancellationToken cancellationToken)
    {
        _context = context;
        
        _texts = new PluginTexts(context.PluginFolder, context.Log);
        _texts.Load(context.Language);
        
        // the sources are files: the ones that come with the plugin, then the ones of the user (a file of the same name replaces
        // the one of the plugin). A source a file can not describe: a class that implements "ILyricsProvider", added to this list
        var userProviders = Path.Combine(context.DataFolder, ProvidersFolderName);
        Directory.CreateDirectory(userProviders);
        var providers = new ProviderLoader(context.HTTP, context.Log).Load([Path.Combine(context.PluginFolder, ProvidersFolderName), userProviders]);
        
        _settings = new LyricsSettings(context.Settings, _texts, providers, userProviders);
        _settings.ShowPage();
        
        var finder = new LyricsFinder(providers, _settings, context.Log);
        var writer = new LyricsWriter(context.Tracks);
        var messages = new LyricsMessages(context, _texts);
        
        new LyricsMenu(context, _texts, finder, writer, messages, _shutdown.Token).Register();
        
        _editorButton = new LyricsEditorButton(context, _texts, finder, messages, _shutdown.Token);
        _editorButton.Register();
        
        _autoPreview = new LyricsAutoPreview(context, _settings, finder);
        _autoPreview.Start();
        
        context.LanguageChanged += OnLanguageChanged;
        return Task.CompletedTask;
    }
    
    public Task ShutdownAsync()
    {
        if (_context != null)
        {
            _context.LanguageChanged -= OnLanguageChanged;
        }
        
        _autoPreview?.Stop();
        _shutdown.Cancel();
        return Task.CompletedTask;
    }
    
    private void OnLanguageChanged(string language)
    {
        // menu items ask for their text every time the menu opens; the page and the editor button have a fixed text
        _texts?.Load(language);
        _settings?.ShowPage();
        _editorButton?.Register();
    }
}
