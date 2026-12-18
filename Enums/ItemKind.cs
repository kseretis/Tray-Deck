namespace TrayDeck.Enums;

/// <summary>What the user can add. The + menu shows one option per value, in this order.</summary>
internal enum ItemKind
{
    /// <summary>A folder inside the deck. It does not exist on disk.</summary>
    Folder,

    /// <summary>A file on the PC, opened when clicked.</summary>
    Shortcut
}
