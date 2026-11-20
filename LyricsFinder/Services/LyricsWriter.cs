using MusicWaffle.OfficialPlugins.LyricsFinder.Models;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.LyricsFinder.Services;

/// <summary>
/// Writes found lyrics into a track file, as unsynchronized lyrics only. Lyrics that are in the file already are never
/// replaced by a search; only "ClearAsync" removes them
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
            // only the plain text: the synced lyrics of the file are not touched (there are none, see "canWrite")
            await _tracks.WriteAsync(location, new TrackChanges { UnsyncedLyrics = result.Plain }, cancellationToken)
                .ConfigureAwait(false);
        }
        
        return canWrite;
    }
    
    /// <summary>
    /// Removes the lyrics (plain and synced) from the file
    /// </summary>
    public Task ClearAsync(string location, CancellationToken cancellationToken)
    {
        // an empty text removes the lyrics of its kind
        return _tracks.WriteAsync(location, new TrackChanges { UnsyncedLyrics = string.Empty, SyncedLyrics = string.Empty }, cancellationToken);
    }
}
