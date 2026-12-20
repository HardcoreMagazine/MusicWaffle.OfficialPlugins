using MusicWaffle.OfficialPlugins.AutoTagger.Services;
using MusicWaffle.Plugins;

namespace MusicWaffle.OfficialPlugins.AutoTagger;

/// <summary>
/// Fills the metadata tags for tracks from the file name (templates the user can change) and, when the user allows it, from web sources.
/// Entry of the plugin: the application creates it, calls "InitializeAsync" and "ShutdownAsync"
/// </summary>
public sealed class AutoTaggerPlugin : IPlugin
{
    private const string ProvidersFolderName = "Providers";
    
    private readonly CancellationTokenSource _shutdown = new();
    
    private IPluginContext? _context;
    private PluginTexts? _texts;
    private TagSettings? _settings;
    
    public Task InitializeAsync(IPluginContext context, CancellationToken cancellationToken)
    {
        _context = context;
        
        _texts = new PluginTexts(context.PluginFolder, context.Log);
        _texts.Load(context.Language);
        
        // the sources are files: first the ones that come with the plugin, then the user's own (a file of the same name replaces the plugin's one).
        // A source that a file cannot describe is a class that implements "ITagProvider"; add it to this list
        var userProviders = Path.Combine(context.DataFolder, ProvidersFolderName);
        Directory.CreateDirectory(userProviders);
        var providers = new ProviderLoader(context.HTTP, context.Log).Load([Path.Combine(context.PluginFolder, ProvidersFolderName), userProviders]);
        
        _settings = new TagSettings(context.Settings, _texts, providers, userProviders);
        _settings.ShowPage();
        
        var finder = new TagFinder(providers, _settings, context.Log);
        var writer = new TagWriter(context.Tracks);
        var parser = new NameParser(context.Log);
        var actions = new AutoTagActions(context.UI, context.Log, _texts, _settings, parser, finder, writer, _shutdown.Token);
        new AutoTagMenu(context.Menu, _texts, actions).Register();
        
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
        // the menu item asks for its text every time the menu opens; the page has fixed texts
        _texts?.Load(language);
        _settings?.ShowPage();
    }
}
