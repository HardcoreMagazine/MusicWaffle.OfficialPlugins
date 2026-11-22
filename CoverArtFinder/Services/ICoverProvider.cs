using MusicWaffle.OfficialPlugins.CoverArtFinder.Models;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// A place the covers come from. The sources of the plugin are files ("Providers/*.json", see "ProviderLoader"); a source that
/// a file can not describe is a class that implements this, added in "CoverArtFinderPlugin.InitializeAsync"
/// </summary>
internal interface ICoverProvider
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
    /// The places a cover for the track may be, the most likely first; empty when the source knows none. Throws when the source can not
    /// be reached or does not understand the request
    /// </summary>
    public Task<IReadOnlyList<CoverCandidate>> FindAsync(CoverQuery query, CancellationToken cancellationToken);
    
    /// <summary>
    /// The picture of the candidate; null when the source has no picture there. Throws when it can not be reached
    /// </summary>
    public Task<CoverImage?> DownloadAsync(CoverCandidate candidate, CancellationToken cancellationToken);
}
