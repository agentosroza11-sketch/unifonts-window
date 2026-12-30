using System.Collections.ObjectModel;
using Microsoft.UI.Xaml.Media;
using Window11FontChanger.Models;

namespace Window11FontChanger.Services;

public sealed class FontSessionService
{
    private static readonly Dictionary<string, string> ElementGlyphs = new(StringComparer.Ordinal)
    {
        [Win32FontMetricsService.ElementIcon] = "\uE8A9",          // ViewAll / Icons
        [Win32FontMetricsService.ElementMessageBoxes] = "\uE8BD",  // Message
        [Win32FontMetricsService.ElementTooltips] = "\uE946",      // Info
        [Win32FontMetricsService.ElementMenus] = "\uE700",         // GlobalNavButton / Menu
        [Win32FontMetricsService.ElementTitleBars] = "\uE737",      // DockTop / Window Title
        [Win32FontMetricsService.ElementPaletteTitles] = "\uE790", // Color / Palette
    };

    private IReadOnlyList<FontFamilyItem>? _installedFonts;
    private Task<IReadOnlyList<FontFamilyItem>>? _installedFontsTask;

    public FontSessionService()
    {
        Settings = AppSettingsService.Load();
        Loc = new LocalizationService
        {
            CurrentLanguage = Settings.Language
        };
        LoadSystemFonts();
    }

    public AppSettings Settings { get; }

    public LocalizationService Loc { get; }

    public ObservableCollection<FontElementItem> Elements { get; } = [];

    public int PendingChangesCount => Elements.Count(item => item.IsModified);

    public event EventHandler? LocalizationChanged;
    public event EventHandler<AppThemeMode>? ThemeModeChanged;
    public event EventHandler? KhmerLineHeightChanged;
    public event EventHandler? UiTypographyChanged;
    public event EventHandler? FontsStateChanged;

    public void LoadSystemFonts()
    {
        Elements.Clear();
        var currentFonts = Win32FontMetricsService.LoadCurrentFonts();
        foreach (string key in Win32FontMetricsService.ElementKeys)
        {
            var spec = currentFonts.TryGetValue(key, out var loaded) ? loaded : FontSpec.WindowsDefault;
            string glyph = ElementGlyphs.TryGetValue(key, out string? g) ? g : "\uE8D2";
            string displayName = Loc.Get(key);
            Elements.Add(new FontElementItem(
                key,
                displayName,
                Loc.Get($"desc_{key}"),
                glyph,
                spec,
                Loc.Format("tooltip_row_edit", displayName)));
        }

        FontsStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public Task<IReadOnlyList<FontFamilyItem>> GetInstalledFontsAsync()
    {
        if (_installedFonts is not null)
        {
            return Task.FromResult(_installedFonts);
        }

        _installedFontsTask ??= Task.Run<IReadOnlyList<FontFamilyItem>>(() =>
        {
            var families = Win32FontMetricsService.GetInstalledFontFamilies();
            var items = families.Select(name => new FontFamilyItem(name)).ToList();
            _installedFonts = items;
            return items;
        });

        return _installedFontsTask;
    }

    public void SetLanguage(AppLanguage language)
    {
        if (Settings.Language == language && Loc.CurrentLanguage == language)
        {
            return;
        }

        Settings.Language = language;
        Loc.CurrentLanguage = language;
        AppSettingsService.Save(Settings);

        foreach (var item in Elements)
        {
            string displayName = Loc.Get(item.Key);
            item.DisplayName = displayName;
            item.Description = Loc.Get($"desc_{item.Key}");
            item.EditTooltip = Loc.Format("tooltip_row_edit", displayName);
        }

        LocalizationChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetThemeMode(AppThemeMode mode)
    {
        if (Settings.ThemeMode == mode)
        {
            return;
        }

        Settings.ThemeMode = mode;
        AppSettingsService.Save(Settings);
        ThemeModeChanged?.Invoke(this, mode);
    }

    public FontFamily GetUiFontFamily()
    {
        var families = new List<string>(4);
        AddUniqueFamily(families, Settings.PrimaryFont);
        AddUniqueFamily(families, Settings.KhmerFont);
        AddUniqueFamily(families, "Leelawadee UI");
        AddUniqueFamily(families, "Segoe UI");
        return new FontFamily(string.Join(", ", families));
    }

    public double GetUiFontDipSize() =>
        Math.Round(Math.Clamp(Settings.UiFontSize, 8.0, 20.0), 1);

    public double GetUiLineHeight(double dipSize) =>
        Math.Round(dipSize * Math.Clamp(Settings.KhmerLineHeight, 1.0, 2.2), 2);

    private static void AddUniqueFamily(List<string> list, string? family)
    {
        if (string.IsNullOrWhiteSpace(family))
        {
            return;
        }

        string trimmed = family.Trim();
        if (!list.Any(existing => string.Equals(existing, trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            list.Add(trimmed);
        }
    }

    public void SetPrimaryFont(string fontFamily)
    {
        string normalized = string.IsNullOrWhiteSpace(fontFamily)
            ? AppSettings.DefaultPrimaryFont
            : fontFamily.Trim();

        if (string.Equals(Settings.PrimaryFont, normalized, StringComparison.Ordinal))
        {
            return;
        }

        Settings.PrimaryFont = normalized;
        AppSettingsService.Save(Settings);
        UiTypographyChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetKhmerFont(string fontFamily)
    {
        string normalized = string.IsNullOrWhiteSpace(fontFamily)
            ? AppSettings.DefaultKhmerFont
            : fontFamily.Trim();

        if (string.Equals(Settings.KhmerFont, normalized, StringComparison.Ordinal))
        {
            return;
        }

        Settings.KhmerFont = normalized;
        AppSettingsService.Save(Settings);
        UiTypographyChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetUiFontSize(double fontSize)
    {
        double clamped = Math.Round(Math.Clamp(fontSize, 8.0, 20.0), 1);
        if (Math.Abs(Settings.UiFontSize - clamped) < 0.001)
        {
            return;
        }

        Settings.UiFontSize = clamped;
        AppSettingsService.Save(Settings);
        UiTypographyChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetKhmerLineHeight(double lineHeight)
    {
        double clamped = Math.Round(Math.Clamp(lineHeight, 1.0, 2.2), 2);
        if (Math.Abs(Settings.KhmerLineHeight - clamped) < 0.001)
        {
            return;
        }

        Settings.KhmerLineHeight = clamped;
        AppSettingsService.Save(Settings);
        KhmerLineHeightChanged?.Invoke(this, EventArgs.Empty);
        UiTypographyChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ResetUiTypographyToDefaults()
    {
        bool changed =
            !string.Equals(Settings.PrimaryFont, AppSettings.DefaultPrimaryFont, StringComparison.Ordinal) ||
            !string.Equals(Settings.KhmerFont, AppSettings.DefaultKhmerFont, StringComparison.Ordinal) ||
            Math.Abs(Settings.UiFontSize - AppSettings.DefaultUiFontSize) >= 0.001 ||
            Math.Abs(Settings.KhmerLineHeight - AppSettings.DefaultLineHeight) >= 0.001;

        Settings.PrimaryFont = AppSettings.DefaultPrimaryFont;
        Settings.KhmerFont = AppSettings.DefaultKhmerFont;
        Settings.UiFontSize = AppSettings.DefaultUiFontSize;
        Settings.KhmerLineHeight = AppSettings.DefaultLineHeight;
        AppSettingsService.Save(Settings);

        if (changed)
        {
            KhmerLineHeightChanged?.Invoke(this, EventArgs.Empty);
            UiTypographyChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void SetElementFont(FontElementItem target, FontSpec font)
    {
        target.Font = font;
        FontsStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetElementFontByKey(string key, FontSpec font)
    {
        var item = Elements.FirstOrDefault(e => string.Equals(e.Key, key, StringComparison.Ordinal));
        if (item is not null)
        {
            item.Font = font;
            FontsStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void ApplyFontToAll(FontSpec font)
    {
        foreach (var item in Elements)
        {
            item.Font = font;
        }

        FontsStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ApplyDefaultPreset()
    {
        foreach (var item in Elements)
        {
            item.Font = FontSpec.WindowsDefault;
        }

        FontsStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ApplyAgentOsPreset()
    {
        foreach (var item in Elements)
        {
            item.Font = FontSpec.AgentOsPreset with { PointSize = item.Font.PointSize };
        }

        FontsStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool ApplyToWindows()
    {
        var fontMap = Elements.ToDictionary(item => item.Key, item => item.Font, StringComparer.Ordinal);
        bool ok = Win32FontMetricsService.ApplyAllFonts(fontMap);

        if (ok)
        {
            foreach (var item in Elements)
            {
                item.MarkAsApplied();
            }

            FontsStateChanged?.Invoke(this, EventArgs.Empty);
        }

        return ok;
    }

    public string FormatWeight(int weight) => weight switch
    {
        <= 300 => Loc.Get("weight_light"),
        >= 700 => Loc.Get("weight_bold"),
        >= 600 => Loc.Get("weight_semibold"),
        _ => Loc.Get("weight_regular")
    };
}
