namespace TrayDeck.Models;

/// <summary>A folder inside the deck. It does not exist on disk.</summary>
internal sealed class Folder : Item
{
    public List<Item> Items { get; init; } = [];
}
