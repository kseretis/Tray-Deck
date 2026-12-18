using System.Text.Json.Serialization;

namespace TrayDeck.Models;

/// <summary>One tile on the deck.</summary>
// "Kind" tells the classes apart in deck.json. Do not change these names: saved decks use them.
[JsonPolymorphic(TypeDiscriminatorPropertyName = "Kind")]
[JsonDerivedType(typeof(Folder), "Folder")]
[JsonDerivedType(typeof(Shortcut), "File")]
internal abstract class Item
{
    public required string Name { get; set; }

    /// <summary>The position inside its own folder, lowest first.</summary>
    public int Order { get; set; }
}
