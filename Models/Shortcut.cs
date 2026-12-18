namespace TrayDeck.Models;

/// <summary>A file on the PC, opened when clicked.</summary>
internal sealed class Shortcut : Item
{
    public required string Path { get; init; }
}
