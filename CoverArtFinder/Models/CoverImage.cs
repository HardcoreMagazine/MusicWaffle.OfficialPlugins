using System.Security.Cryptography;

namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Models;

/// <summary>
/// A picture a source gave: JPEG or PNG, as the source stores it
/// </summary>
internal sealed class CoverImage
{
    public required byte[] Data { get; init; }
    
    /// <summary>
    /// Name of the source
    /// </summary>
    public required string Source { get; init; }
    
    /// <summary>
    /// Where the picture came from
    /// </summary>
    public required string Url { get; init; }
    
    public string Label { get; init; } = string.Empty;
    
    /// <summary>
    /// Tells the same picture from another one, wherever it came from
    /// </summary>
    public string GetHash()
    {
        return Convert.ToHexString(SHA256.HashData(Data));
    }
}
