using System.Text.Json;

namespace SpoolBuddyViewer.Services;

public sealed class AppSettings
{
    public string? LastFile { get; set; }
    public string Language { get; set; } = "en";
}

/// <summary>Stores user settings as JSON in %AppData%\SpoolBuddyViewer\settings.json.</summary>
public static class SettingsService
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "SpoolBuddyViewer",
        "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath)) ?? new AppSettings();
            }
        }
        catch
        {
            // Broken settings file: start with defaults.
        }
        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // Settings are a convenience only; never crash because of them.
        }
    }
}
