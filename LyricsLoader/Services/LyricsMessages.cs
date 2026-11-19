using MusicWaffle.Plugins;

namespace MusicWaffle.OfficialPlugins.LyricsLoader.Services;

/// <summary>
/// The few messages the user gets when a search he asked for did not give lyrics
/// </summary>
internal sealed class LyricsMessages
{
    private readonly IPluginContext _context;
    private readonly PluginTexts _texts;
    
    public LyricsMessages(IPluginContext context, PluginTexts texts)
    {
        _context = context;
        _texts = texts;
    }
    
    public Task NoTagsAsync()
    {
        return _context.UI.ShowMessageAsync(_texts["Message_Title"], _texts["Message_NoTags"]);
    }
    
    public Task NotFoundAsync()
    {
        return _context.UI.ShowMessageAsync(_texts["Message_Title"], _texts["Message_NotFound"]);
    }
    
    /// <summary>
    /// Logs the exception and tells the user in a short way
    /// </summary>
    public Task FailedAsync(Exception exception)
    {
        _context.Log.Error("Lyrics search failed", exception);
        return _context.UI.ShowMessageAsync(_texts["Message_Title"], $"{_texts["Message_Failed"]} {exception.Message}");
    }
}
