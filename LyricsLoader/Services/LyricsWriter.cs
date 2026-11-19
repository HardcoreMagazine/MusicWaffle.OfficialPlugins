using MusicWaffle.OfficialPlugins.LyricsLoader.Models;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.LyricsLoader.Services;

/// <summary>
/// Writes found lyrics into a track file. Lyrics that are in the file already are never replaced
/// </summary>
internal sealed class LyricsWriter
{
    private readonly IPluginTracks _tracks;
    
    public LyricsWriter(IPluginTracks tracks)
    {
        _tracks = tracks;
    }
    
    /// <summary>
    /// False when nothing was written: the file has lyrics already (the file is read again, the menu may be old), or it is gone
    /// </summary>
    public async Task<bool> WriteAsync(string location, LyricsResult result, CancellationToken cancellationToken)
    {
        var details = await _tracks.ReadAsync(location, cancellationToken).ConfigureAwait(false);
        var canWrite = details != null
                       && string.IsNullOrWhiteSpace(details.UnsyncedLyrics)
                       && string.IsNullOrWhiteSpace(details.SyncedLyrics);
        if (canWrite)
        {
            // a text that is null is not touched: a provider with synced lyrics only writes the synced ones
            await _tracks.WriteAsync(location, new TrackChanges { UnsyncedLyrics = result.Plain, SyncedLyrics = result.Synced }, cancellationToken)
                .ConfigureAwait(false);
        }
        
        return canWrite;
    }
}
