using System.Text.Json;
using System.Text.Json.Serialization;

namespace Window11FontChanger.Services;

public enum AppThemeMode
{
    System,
    Dark,
    Light
}

public sealed class AppSettings
{
    public AppLanguage Language { get; set; } = AppLanguage.Khmer;
    public AppThemeMode ThemeMode { get; set; } = AppThemeMode.System;
    public bool ShowShortcutHintsBar { get; set; } = true;
    public double KhmerLineHeight { get; set; } = 1.45;

    public AppSettings Clone() => new()
    {
        Language = Language,
        ThemeMode = ThemeMode,
        ShowShortcutHintsBar = ShowShortcutHintsBar,
        KhmerLineHeight = KhmerLineHeight
    };
}

public static class AppSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string SettingsFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Unifonts",
        "settings.json");

    public static AppSettings Load()
    {
        try
        {
            string path = SettingsFilePath;
            if (!File.Exists(path))
            {
                return new AppSettings();
            }

            string json = File.ReadAllText(path);
            var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            if (loaded is null)
            {
                return new AppSettings();
            }

            loaded.KhmerLineHeight = Math.Clamp(loaded.KhmerLineHeight, 1.15, 2.2);
            return loaded;
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            string path = SettingsFilePath;
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            settings.KhmerLineHeight = Math.Clamp(settings.KhmerLineHeight, 1.15, 2.2);
            string json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(path, json);
        }
        catch
        {
            // Ignore settings write failures on read-only environments
        }
    }
}
