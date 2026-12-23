namespace TrayDeck.Models;

/// <summary>The options the user can change.</summary>
internal sealed class UserSettings
{
    /// <summary>Open the pop-up when the pointer rests on the tray icon.</summary>
    public bool OpenOnHover { get; set; }

    /// <summary>Start TrayDeck when the current user signs in to Windows.</summary>
    public bool StartWithWindows { get; set; }
}
