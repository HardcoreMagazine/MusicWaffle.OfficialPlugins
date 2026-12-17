using System.Globalization;
using System.Text;

namespace MusicWaffle.OfficialPlugins.RadioExporter.Services;

/// <summary>
/// The name of a saved file: the title of the station (its address when it has no title) with what a file name may not have replaced by "_",
/// cut so that the name fits on every system, then the date and time of the save: "Groove Salad 2026-12-17 14-32-07.mp3"
/// </summary>
internal static class ClipFileName
{
    public const string Extension = ".mp3";
    
    // used when there is neither a title nor an address
    private const string FallbackName = "radio";
    private const string Replacement = "_";
    
    // what Windows does not allow, on every system: a file may be copied from Linux to Windows
    private const string Forbidden = "\\/:*?\"<>|";
    private const string StampFormat = "yyyy-MM-dd HH-mm-ss";
    
    // the title part is cut at this many characters and bytes (UTF-8): a name has up to 255 bytes on Linux, and the rest of the name
    // (a space, the stamp, ".mp3", ".part" while it is written) has 29 of them
    private const int MaxChars = 100;
    private const int MaxBytes = 200;
    
    /// <param name="title">Title of the station</param>
    /// <param name="location">Address of the station: used when there is no title</param>
    /// <param name="time">Time of the save</param>
    public static string Build(string title, string location, DateTime time)
    {
        var name = Clean(title);
        if (name.Length == 0)
        {
            name = Clean(location);
        }
        
        if (name.Length == 0)
        {
            name = FallbackName;
        }
        
        return $"{name} {time.ToString(StampFormat, CultureInfo.InvariantCulture)}{Extension}";
    }
    
    private static string Clean(string text)
    {
        var result = new StringBuilder();
        var chars = 0;
        var bytes = 0;
        foreach (var rune in text.Trim().EnumerateRunes())
        {
            var size = rune.Utf8SequenceLength;
            if (chars >= MaxChars || bytes + size > MaxBytes)
            {
                break;
            }
            
            result.Append(IsForbidden(rune) ? Replacement : rune.ToString());
            chars++;
            bytes += size;
        }
        
        return result.ToString().TrimEnd();
    }
    
    private static bool IsForbidden(Rune rune)
    {
        return Rune.IsControl(rune) || (rune.IsAscii && Forbidden.Contains((char)rune.Value));
    }
}
