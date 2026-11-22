using System.Runtime.ExceptionServices;
using MusicWaffle.OfficialPlugins.AutoTagger.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.AutoTagger.Services;

/// <summary>
/// Asks the sources that are switched on one after another, the first one that has tags for the track wins
/// </summary>
internal sealed class TagFinder
{
    private readonly IReadOnlyList<ITagProvider> _providers;
    private readonly TagSettings _settings;
    private readonly IPluginLog _log;
    
    /// <param name="providers">In the order they are asked</param>
    public TagFinder(IReadOnlyList<ITagProvider> providers, TagSettings settings, IPluginLog log)
    {
        _providers = providers;
        _settings = settings;
        _log = log;
    }
    
    /// <summary>
    /// Null when the sources that answered have no tags for the track (or no source is switched on). Throws only when
    /// sources were asked and none of them answered
    /// </summary>
    public async Task<TagValues?> FindAsync(TagQuery query, CancellationToken cancellationToken)
    {
        Exception? failure = null;
        var answered = false;
        foreach (var provider in _providers.Where(_settings.IsEnabled))
        {
            try
            {
                var found = await provider.FindAsync(query, cancellationToken).ConfigureAwait(false);
                answered = true;
                if (found != null)
                {
                    return found;
                }
                
                _log.Info($"Tag source '{provider.Name}' has no tags for '{query.Artist} - {query.Title}'");
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                failure = ex;
                _log.Error($"Tag source '{provider.Name}' did not answer: {ex.Message}");
            }
        }
        
        if (!answered && failure != null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
        
        return null;
    }
}
