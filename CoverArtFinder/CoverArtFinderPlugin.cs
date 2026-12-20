using MusicWaffle.OfficialPlugins.CoverArtFinder.Services;
using MusicWaffle.Plugins;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder;

/// <summary>
/// Finds the front cover of tracks on the web: for the tracks selected in a table (the Auto-Tag menu) and for the track in the editor
/// (a button on the Cover art tab). Entry of the plugin: the application creates it, calls "InitializeAsync" and "ShutdownAsync"
/// </summary>
public sealed class CoverArtFinderPlugin : IPlugin
{
    private const string ProvidersFolderName = "Providers";
    
    private readonly CancellationTokenSource _shutdown = new();
    
    private IPluginContext? _context;
    private PluginTexts? _texts;
    private CoverSettings? _settings;
    private CoverEditorButton? _editorButton;
    
    public Task InitializeAsync(IPluginContext context, CancellationToken cancellationToken)
    {
        _context = context;
        
        _texts = new PluginTexts(context.PluginFolder, context.Log);
        _texts.Load(context.Language);
        
        // the sources are files: first the ones that come with the plugin, then the user's own (a file of the same name replaces the plugin's one).
        // A source that a file cannot describe is a class that implements "ICoverProvider"; add it to this list
        var userProviders = Path.Combine(context.DataFolder, ProvidersFolderName);
        Directory.CreateDirectory(userProviders);
        var providers = 
            new ProviderLoader(context.HTTP, context.Log).Load([Path.Combine(context.PluginFolder, ProvidersFolderName), userProviders]);
        
        _settings = new CoverSettings(context.Settings, _texts, providers, userProviders);
        _settings.ShowPage();
        
        var finder = new CoverFinder(providers, _settings, context.Log);
        var writer = new CoverWriter(context.Tracks);
        var actions = new CoverActions(context.UI, context.Log, _texts, _settings, finder, writer, _shutdown.Token);
        new CoverMenu(context.Menu, _texts, actions).Register();
        
        _editorButton = new CoverEditorButton(context.Editor, context.Log, _texts, _settings, finder, _shutdown.Token);
        _editorButton.Register();
        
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
        // the menu item asks for its text every time the menu opens; the page and the editor button have a fixed text
        _texts?.Load(language);
        _settings?.ShowPage();
        _editorButton?.Register();
    }
}
