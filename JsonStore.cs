using System.Text.Json;

namespace TrayDeck;

/// <summary>Loads and saves one object as a JSON file.</summary>
internal sealed class JsonStore<T>(string filePath) where T : new()
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        AllowOutOfOrderMetadataProperties = true // "Kind" may be anywhere in a hand-edited deck
    };

    public T Load()
    {
        if (!File.Exists(filePath)) return new T();
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(filePath), Options) ?? new T();
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            // NotSupportedException: an item without a "Kind".
            // Keep the unreadable file, so the next save does not destroy it.
            File.Move(filePath, filePath + ".bad", overwrite: true);
            return new T();
        }
    }

    public void Save(T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

        // Write to a second file first, so a crash cannot leave a half-written file.
        string temp = filePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(value, Options));
        File.Move(temp, filePath, overwrite: true);
    }
}
