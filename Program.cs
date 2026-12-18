using System.Text.Json;
using TrayDeck.Models;

namespace TrayDeck;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Only one copy, so there is never a second tray icon. A fixed name, not AppName:
        // two copies must recognise each other even after a rename.
        using var mutex = new Mutex(true, @"Local\TrayDeck", out bool isFirst);
        if (!isFirst) return;

        ApplicationConfiguration.Initialize();

        string settingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        AppSettings settings;
        try
        {
            settings = AppSettings.Load(settingsPath);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            // Stop, because with the default paths the user's deck could seem to be gone.
            MessageBox.Show($"The settings file could not be read:\n{settingsPath}\n\n{ex.Message}",
                "TrayDeck", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Application.Run(new TrayContext(settings));
    }
}
