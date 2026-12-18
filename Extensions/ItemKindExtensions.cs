using TrayDeck.Enums;

namespace TrayDeck.Extensions;

internal static class ItemKindExtensions
{
    /// <summary>The text shown in the + menu.</summary>
    public static string GetLabel(this ItemKind kind) => kind switch
    {
        ItemKind.Folder => "New folder...",
        ItemKind.Shortcut => "Choose a file...",
        _ => kind.ToString()
    };
}
