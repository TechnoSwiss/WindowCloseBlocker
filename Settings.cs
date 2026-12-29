using System.Text.Json;
using System.Text.Json.Serialization;

namespace WindowCloseBlocker;

[JsonConverter(typeof(JsonStringEnumConverter))]
enum BlockerSize { Small, Medium, Large }

/// <summary>User preferences, stored in %APPDATA%\WindowCloseBlocker\settings.json.</summary>
sealed class Settings
{
    public int PauseSeconds { get; set; } = 10;
    public BlockerSize Size { get; set; } = BlockerSize.Medium;

    static string Dir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WindowCloseBlocker");

    static string FilePath => Path.Combine(Dir, "settings.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
                s.PauseSeconds = Math.Clamp(s.PauseSeconds, 1, 3600);
                return s;
            }
        }
        catch
        {
            // Corrupt or unreadable settings: fall back to defaults.
        }
        return new Settings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // Not worth interrupting the user over.
        }
    }
}
