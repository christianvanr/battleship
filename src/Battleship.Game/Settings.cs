using System.Text.Json;
using Battleship.Core;

namespace Battleship.Game;

/// <summary>User preferences, stored as JSON next to the high scores.</summary>
public sealed class Settings
{
    public bool Sound { get; set; } = true;
    public bool Music { get; set; } = true;

    public static Settings Load()
    {
        try
        {
            if (File.Exists(Storage.SettingsPath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(Storage.SettingsPath)) ?? new Settings();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { }
        return new Settings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Storage.DataDirectory);
            File.WriteAllText(Storage.SettingsPath, JsonSerializer.Serialize(this));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
