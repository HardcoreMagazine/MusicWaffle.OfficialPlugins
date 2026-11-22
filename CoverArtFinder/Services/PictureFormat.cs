namespace MusicWaffle.OfficialPlugins.CoverArtFinder.Services;

/// <summary>
/// Tells a picture the application can use (JPEG, PNG) from anything else a server may send (an error page, another format)
/// </summary>
internal static class PictureFormat
{
    private static readonly byte[] JpegStart = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PngStart = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    
    /// <summary>
    /// True when the data starts like a JPEG or a PNG file
    /// </summary>
    public static bool IsSupported(byte[] data)
    {
        return StartsWith(data, JpegStart) || StartsWith(data, PngStart);
    }
    
    private static bool StartsWith(byte[] data, byte[] start)
    {
        return data.Length > start.Length && data.AsSpan(0, start.Length).SequenceEqual(start);
    }
}
