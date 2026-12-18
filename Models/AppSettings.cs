using System.Text.Json;

namespace TrayDeck.Models;

/// <summary>The contents of appsettings.json: set by us, only read by the app.
/// What the user chooses is in <see cref="UserSettings"/>.</summary>
internal sealed class AppSettings
{
    private static readonly JsonSerializerOptions Options = new()
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    // These defaults apply when the file, or a line in it, is missing.
    public string AppName { get; init; } = "TrayDeck";
    public string DeckPath { get; init; } = @"%APPDATA%\TrayDeck\deck.json";
    public string UserSettingsPath { get; init; } = @"%APPDATA%\TrayDeck\settings.json";

    /// <summary>Milliseconds the pointer must rest on the tray icon.</summary>
    public int HoverOpenDelay { get; init; } = 250;

    /// <summary>Milliseconds the pointer may be away before the pop-up closes.</summary>
    public int HoverCloseDelay { get; init; } = 750;

    /// <exception cref="JsonException">The file is not valid.</exception>
    public static AppSettings Load(string filePath)
    {
        if (!File.Exists(filePath)) return new AppSettings();

        AppSettings settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(filePath), Options)
            ?? throw new JsonException("The file is empty.");
        settings.Validate();
        return settings;
    }

    /// <summary>Fills in variables such as %APPDATA% and makes the path absolute.</summary>
    public static string ResolvePath(string path) =>
        Path.GetFullPath(Environment.ExpandEnvironmentVariables(path), AppContext.BaseDirectory);

    private void Validate()
    {
        foreach ((string name, string value) in new[]
            { (nameof(AppName), AppName), (nameof(DeckPath), DeckPath), (nameof(UserSettingsPath), UserSettingsPath) })
        {
            if (string.IsNullOrWhiteSpace(value)) throw new JsonException($"{name} is empty.");
        }
        if (AppName.Length > 60) throw new JsonException($"{nameof(AppName)} is longer than 60 characters.");
        if (HoverOpenDelay < 1) throw new JsonException($"{nameof(HoverOpenDelay)} must be at least 1.");
        if (HoverCloseDelay < 0) throw new JsonException($"{nameof(HoverCloseDelay)} cannot be negative.");
    }
}
