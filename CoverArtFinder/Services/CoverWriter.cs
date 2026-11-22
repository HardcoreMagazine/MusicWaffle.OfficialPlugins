using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// Reads and writes the front cover of a track file. No other picture of the file, no tag and no lyrics are ever touched
/// </summary>
internal sealed class CoverWriter
{
    private readonly IPluginTracks _tracks;
    
    public CoverWriter(IPluginTracks tracks)
    {
        _tracks = tracks;
    }
    
    /// <summary>
    /// The front cover the file has now (JPEG or PNG as it is stored); null when it has none
    /// </summary>
    public async Task<byte[]?> ReadFrontAsync(string location, CancellationToken cancellationToken)
    {
        var pictures = await _tracks.ReadPicturesAsync(location, cancellationToken).ConfigureAwait(false);
        var front = pictures.FirstOrDefault(x => x.Type == PictureType.Front);
        return front == null ? null : front.Data;
    }
    
    /// <summary>
    /// Puts the picture in as the front cover of the file, in place of the one it has
    /// </summary>
    /// <exception cref="FileNotFoundException">The file does not exist or can not be written</exception>
    public Task WriteFrontAsync(string location, byte[] picture, CancellationToken cancellationToken)
    {
        var pictures = new Dictionary<PictureType, byte[]?> { [PictureType.Front] = picture };
        return _tracks.WriteAsync(location, new TrackChanges { Pictures = pictures }, cancellationToken);
    }
}
