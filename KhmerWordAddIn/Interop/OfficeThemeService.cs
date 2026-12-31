using Microsoft.Win32;
using System.Drawing;

namespace KhmerWordAddIn.Interop;

public enum OfficeThemeMode
{
    Light,
    Dark,
    HighContrast
}

public sealed record ThemePalette(
    OfficeThemeMode Mode,
    Color Surface,
    Color Border,
    Color Text,
    Color SubText,
    Color BadgeNormal,
    Color BadgeHover,
    Color BadgeSelected,
    Color BadgeSelectedText);

/// <summary>
/// Detects Microsoft Office's active UI theme (White / Colorful / Dark Gray / Black / Use System)
/// and Windows High Contrast mode so popups and WPF task panes blend natively with Word.
/// </summary>
public static class OfficeThemeService
{
    public static OfficeThemeMode GetCurrentThemeMode()
    {
        if (System.Windows.Forms.SystemInformation.HighContrast)
        {
            return OfficeThemeMode.HighContrast;
        }

        try
        {
            // Office 16.0 UI Theme values: 0 = Colorful, 3 = Dark Gray, 4 = Black, 5 = White, 6 = Use System
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Office\16.0\Common");
            object? val = key?.GetValue("UI Theme");
            if (val is int themeId)
            {
                return themeId switch
                {
                    3 or 4 => OfficeThemeMode.Dark,
                    0 or 5 => OfficeThemeMode.Light,
                    6 => IsWindowsDarkMode() ? OfficeThemeMode.Dark : OfficeThemeMode.Light,
                    _ => IsWindowsDarkMode() ? OfficeThemeMode.Dark : OfficeThemeMode.Light
                };
            }
        }
        catch
        {
            // Fallback to Windows theme
        }

        return IsWindowsDarkMode() ? OfficeThemeMode.Dark : OfficeThemeMode.Light;
    }

    public static ThemePalette GetPalette()
    {
        var mode = GetCurrentThemeMode();
        return mode switch
        {
            OfficeThemeMode.HighContrast => new ThemePalette(
                mode,
                SystemColors.Window,
                SystemColors.WindowFrame,
                SystemColors.WindowText,
                SystemColors.GrayText,
                SystemColors.Window,
                SystemColors.Highlight,
                SystemColors.Highlight,
                SystemColors.HighlightText),

            OfficeThemeMode.Dark => new ThemePalette(
                mode,
                Surface: Color.FromArgb(38, 38, 38),
                Border: Color.FromArgb(72, 72, 72),
                Text: Color.FromArgb(243, 243, 243),
                SubText: Color.FromArgb(180, 180, 180),
                BadgeNormal: Color.FromArgb(50, 50, 50),
                BadgeHover: Color.FromArgb(66, 66, 66),
                BadgeSelected: Color.FromArgb(0, 120, 212),
                BadgeSelectedText: Color.White),

            _ => new ThemePalette(
                mode,
                Surface: Color.FromArgb(252, 252, 252),
                Border: Color.FromArgb(210, 210, 210),
                Text: Color.FromArgb(32, 32, 32),
                SubText: Color.FromArgb(100, 100, 100),
                BadgeNormal: Color.White,
                BadgeHover: Color.FromArgb(227, 242, 253),
                BadgeSelected: Color.FromArgb(0, 103, 192),
                BadgeSelectedText: Color.White)
        };
    }

    private static bool IsWindowsDarkMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            object? val = key?.GetValue("AppsUseLightTheme");
            return val is int i && i == 0;
        }
        catch
        {
            return false;
        }
    }
}
