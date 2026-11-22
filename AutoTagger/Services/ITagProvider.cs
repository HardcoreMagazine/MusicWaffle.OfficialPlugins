using MusicWaffle.OfficialPlugins.AutoTagger.Models;

namespace MusicWaffle.OfficialPlugins.AutoTagger.Services;

/// <summary>
/// A place the tags come from. The sources of the plugin are files ("Providers/*.json", see "ProviderLoader"); a source that
/// a file can not describe is a class that implements this, added in "AutoTaggerPlugin.InitializeAsync"
/// </summary>
internal interface ITagProvider
{
    /// <summary>
    /// Name of the file (without ".json"); the setting that switches the source on and off is made from it
    /// </summary>
    public string ID { get; }
    
    /// <summary>
    /// Shown in the settings and in the log
    /// </summary>
    public string Name { get; }
    
    /// <summary>
    /// Shown under the name in the settings, empty when there is none
    /// </summary>
    public string Description { get; }
    
    /// <summary>
    /// Sources with a higher quality are asked first
    /// </summary>
    public int Quality { get; }
    
    /// <summary>
    /// The setting of the source before the user has changed it
    /// </summary>
    public bool EnabledByDefault { get; }
    
    /// <summary>
    /// Null when the provider has no tags for the track. Throws when the provider can not be reached or does not understand the request
    /// </summary>
    public Task<TagValues?> FindAsync(TagQuery query, CancellationToken cancellationToken);
}
