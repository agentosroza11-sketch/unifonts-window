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
    public const string DefaultPrimaryFont = "Segoe UI";
    public const string DefaultKhmerFont = "AgentosUI";
    public const double DefaultUiFontSize = 11.0;
    public const double DefaultLineHeight = 1.25;

    public AppLanguage Language { get; set; } = AppLanguage.Khmer;
    public AppThemeMode ThemeMode { get; set; } = AppThemeMode.System;
    public bool ShowShortcutHintsBar { get; set; } = true;
    public string PrimaryFont { get; set; } = DefaultPrimaryFont;
    public string KhmerFont { get; set; } = DefaultKhmerFont;
    public double UiFontSize { get; set; } = DefaultUiFontSize;
    public double KhmerLineHeight { get; set; } = DefaultLineHeight;

    public void Normalize()
    {
        PrimaryFont = string.IsNullOrWhiteSpace(PrimaryFont) ? DefaultPrimaryFont : PrimaryFont.Trim();
        KhmerFont = string.IsNullOrWhiteSpace(KhmerFont) ? DefaultKhmerFont : KhmerFont.Trim();
        UiFontSize = Math.Round(Math.Clamp(UiFontSize, 8.0, 20.0), 1);
        KhmerLineHeight = Math.Round(Math.Clamp(KhmerLineHeight, 1.0, 2.2), 2);
    }

    public AppSettings Clone() => new()
    {
        Language = Language,
        ThemeMode = ThemeMode,
        ShowShortcutHintsBar = ShowShortcutHintsBar,
        PrimaryFont = PrimaryFont,
        KhmerFont = KhmerFont,
        UiFontSize = UiFontSize,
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

            loaded.Normalize();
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

            settings.Normalize();
            string json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(path, json);
        }
        catch
        {
            // Ignore settings write failures on read-only environments
        }
    }
}
