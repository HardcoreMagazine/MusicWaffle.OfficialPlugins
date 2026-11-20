using MusicWaffle.Plugins;

namespace MusicWaffle.OfficialPlugins.LyricsLoader.Services;

/// <summary>
/// The few messages and questions the user gets while he works with the lyrics. A failure (no network, a server that
/// refuses) is no message: it is logged and the track is treated as one without lyrics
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
    
    public Task NoMoreAsync()
    {
        return _context.UI.ShowMessageAsync(_texts["Message_Title"], _texts["Message_NoMore"]);
    }
    
    /// <summary>
    /// False when the user does not want the lyrics of the file deleted
    /// </summary>
    public Task<bool> ConfirmDeleteAsync()
    {
        return _context.UI.ConfirmAsync(_texts["Message_Title"], _texts["Message_ConfirmDelete"], 
            _texts["Message_DeleteAndSearch"], _texts["Message_Cancel"]);
    }
}
