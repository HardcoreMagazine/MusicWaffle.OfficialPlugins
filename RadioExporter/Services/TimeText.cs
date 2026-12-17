using System.Globalization;

namespace MusicWaffle.OfficialPlugins.RadioExporter.Services;

/// <summary>
/// A length of time as the plugin shows it
/// </summary>
internal static class TimeText
{
    /// <summary>
    /// "12:40", and "1:05:09" from one hour on (the part of a second is cut off)
    /// </summary>
    public static string Format(double seconds)
    {
        var time = TimeSpan.FromSeconds(Math.Floor(Math.Max(0d, seconds)));
        return time.TotalHours >= 1d
            ? time.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture)
            : time.ToString(@"m\:ss", CultureInfo.InvariantCulture);
    }
}
