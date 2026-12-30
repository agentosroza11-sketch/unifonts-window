using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Graphics;
using Windows.System;
using Windows.UI.Core;
using Windows.UI.ViewManagement;
using Window11FontChanger.Dialogs;
using Window11FontChanger.Models;
using Window11FontChanger.Pages;
using Window11FontChanger.Services;

namespace Window11FontChanger;

public sealed partial class MainWindow : Window
{
    private readonly UISettings _uiSettings = new();
    private AppThemeMode _themeMode;
    private bool _dialogOpen;

    public FontSessionService Session { get; } = new();

    public event EventHandler<ElementTheme>? EffectiveThemeChanged;

    public MainWindow()
    {
        InitializeComponent();

        _themeMode = Session.Settings.ThemeMode;

        Title = Session.Loc.Get("window_title");
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        string iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
        if (File.Exists(iconPath))
        {
            AppWindow.SetIcon(iconPath);
        }

        ConfigureWindowSizeAndPosition();

        _uiSettings.ColorValuesChanged += OnSystemColorValuesChanged;
        Closed += OnWindowClosed;

        Session.LocalizationChanged += OnSessionLocalizationChanged;
        Session.ThemeModeChanged += OnSessionThemeModeChanged;
        Session.UiTypographyChanged += OnSessionUiTypographyChanged;
        Session.FontsStateChanged += OnSessionFontsStateChanged;

        RootGrid.Loaded += OnRootLoaded;
        RootGrid.ActualThemeChanged += (_, _) =>
        {
            UpdateTitleBarColors();
            EffectiveThemeChanged?.Invoke(this, EffectiveTheme);
        };

        ApplyThemeMode(_themeMode);
        ApplyUiTypography();
        ApplyShellLocalization();
        UpdatePendingBadge();
    }

    private void OnRootLoaded(object sender, RoutedEventArgs e)
    {
        UpdateTitleBarColors();
        ApplyShellLocalization();

        if (ContentFrame.Content is null)
        {
            RootNavView.SelectedItem = NavSystemFontsItem;
            ContentFrame.Navigate(typeof(SystemFontsPage), this, new SuppressNavigationTransitionInfo());
        }
    }

    private void OnWindowClosed(object sender, WindowEventArgs args)
    {
        _uiSettings.ColorValuesChanged -= OnSystemColorValuesChanged;
        Session.LocalizationChanged -= OnSessionLocalizationChanged;
        Session.ThemeModeChanged -= OnSessionThemeModeChanged;
        Session.UiTypographyChanged -= OnSessionUiTypographyChanged;
        Session.FontsStateChanged -= OnSessionFontsStateChanged;
    }

    public ElementTheme EffectiveTheme
    {
        get
        {
            if (_themeMode == AppThemeMode.Dark)
            {
                return ElementTheme.Dark;
            }
            if (_themeMode == AppThemeMode.Light)
            {
                return ElementTheme.Light;
            }
            return IsSystemDarkTheme() ? ElementTheme.Dark : ElementTheme.Light;
        }
    }

    public ElementTheme CurrentDialogTheme => _themeMode switch
    {
        AppThemeMode.Dark => ElementTheme.Dark,
        AppThemeMode.Light => ElementTheme.Light,
        _ => IsSystemDarkTheme() ? ElementTheme.Dark : ElementTheme.Light
    };

    public static ElementTheme ToElementTheme(AppThemeMode mode) => mode switch
    {
        AppThemeMode.Dark => ElementTheme.Dark,
        AppThemeMode.Light => ElementTheme.Light,
        _ => ElementTheme.Default
    };

    public static FontFamily GetUiFontFamily(AppLanguage language) =>
        new("Segoe UI, AgentosUI, Leelawadee UI");

    private void OnSessionThemeModeChanged(object? sender, AppThemeMode mode)
    {
        ApplyThemeMode(mode);
    }

    private void OnSessionLocalizationChanged(object? sender, EventArgs e)
    {
        ApplyShellLocalization();
    }

    private void OnSessionUiTypographyChanged(object? sender, EventArgs e)
    {
        ApplyUiTypography();
    }

    private void ApplyUiTypography()
    {
        var fontFamily = Session.GetUiFontFamily();
        double fontSize = Session.GetUiFontDipSize();

        AppTitleBar.FontFamily = fontFamily;
        AppTitleBar.FontSize = fontSize;

        RootNavView.FontFamily = fontFamily;
        RootNavView.FontSize = fontSize;

        NavSystemFontsItem.FontFamily = fontFamily;
        NavSystemFontsItem.FontSize = fontSize;

        NavFontExplorerItem.FontFamily = fontFamily;
        NavFontExplorerItem.FontSize = fontSize;

        NavShortcutsItem.FontFamily = fontFamily;
        NavShortcutsItem.FontSize = fontSize;

        if (RootNavView.SettingsItem is NavigationViewItem settingsItem)
        {
            settingsItem.FontFamily = fontFamily;
            settingsItem.FontSize = fontSize;
        }

        ContentFrame.FontFamily = fontFamily;
        ContentFrame.FontSize = fontSize;
    }

    private void OnSessionFontsStateChanged(object? sender, EventArgs e)
    {
        UpdatePendingBadge();
    }

    private void ApplyThemeMode(AppThemeMode mode)
    {
        _themeMode = mode;
        RootGrid.RequestedTheme = ToElementTheme(mode);
        UpdateTitleBarColors();
        EffectiveThemeChanged?.Invoke(this, EffectiveTheme);
    }

    private void ApplyShellLocalization()
    {
        var loc = Session.Loc;
        string windowTitle = loc.Get("window_title");
        Title = windowTitle;
        AppTitleBar.Title = windowTitle;
        AppTitleBar.Subtitle = $"v{loc.Get("version")}";

        NavSystemFontsItem.Content = loc.Get("nav_system_fonts");
        NavFontExplorerItem.Content = loc.Get("nav_font_explorer");
        NavShortcutsItem.Content = loc.Get("nav_shortcuts");

        if (RootNavView.SettingsItem is NavigationViewItem settingsItem)
        {
            settingsItem.Content = loc.Get("nav_settings");
        }

        ApplyUiTypography();
    }

    private void UpdatePendingBadge()
    {
        int pending = Session.PendingChangesCount;
        PendingChangesBadge.Value = pending;
        PendingChangesBadge.Visibility = pending > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    public void NavigateToSystemFonts()
    {
        if (ContentFrame.CurrentSourcePageType != typeof(SystemFontsPage))
        {
            RootNavView.SelectedItem = NavSystemFontsItem;
            ContentFrame.Navigate(typeof(SystemFontsPage), this, new EntranceNavigationTransitionInfo());
        }
    }

    public void NavigateToSettings()
    {
        if (ContentFrame.CurrentSourcePageType != typeof(SettingsPage))
        {
            RootNavView.SelectedItem = RootNavView.SettingsItem;
            ContentFrame.Navigate(typeof(SettingsPage), this, new EntranceNavigationTransitionInfo());
        }
    }

    private void OnPaneToggleRequested(TitleBar sender, object args)
    {
        RootNavView.IsPaneOpen = !RootNavView.IsPaneOpen;
    }

    private async void OnNavItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        if (args.InvokedItemContainer == NavShortcutsItem)
        {
            await ShowShortcutsDialogAsync();
        }
    }

    private void OnNavSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.IsSettingsSelected)
        {
            if (ContentFrame.CurrentSourcePageType != typeof(SettingsPage))
            {
                ContentFrame.Navigate(typeof(SettingsPage), this, new EntranceNavigationTransitionInfo());
            }
            return;
        }

        if (args.SelectedItemContainer is NavigationViewItem { Tag: string tag })
        {
            Type? targetType = tag switch
            {
                "fonts" => typeof(SystemFontsPage),
                "explorer" => typeof(FontExplorerPage),
                _ => null
            };

            if (targetType is not null && ContentFrame.CurrentSourcePageType != targetType)
            {
                ContentFrame.Navigate(targetType, this, new EntranceNavigationTransitionInfo());
            }
        }
    }

    public async Task ShowShortcutsDialogAsync()
    {
        if (_dialogOpen || RootGrid.XamlRoot is null)
        {
            return;
        }

        _dialogOpen = true;
        try
        {
            var dialog = new ShortcutsDialog(
                Session.Loc,
                Session.GetUiFontFamily(),
                Session.GetUiFontDipSize(),
                RootGrid.XamlRoot,
                CurrentDialogTheme);
            await dialog.ShowAsync();
        }
        finally
        {
            _dialogOpen = false;
        }
    }

    public async Task<FontSpec?> ShowFontPickerDialogAsync(string title, FontSpec initialFont)
    {
        if (_dialogOpen || RootGrid.XamlRoot is null)
        {
            return null;
        }

        _dialogOpen = true;
        try
        {
            var installed = await Session.GetInstalledFontsAsync();
            var dialog = new FontPickerDialog(
                title,
                initialFont,
                installed,
                Session.Loc,
                Session.GetUiFontFamily(),
                Session.GetUiFontDipSize(),
                Session.Settings.KhmerLineHeight,
                RootGrid.XamlRoot,
                CurrentDialogTheme);

            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                return dialog.SelectedFont;
            }

            return null;
        }
        finally
        {
            _dialogOpen = false;
        }
    }

    private async void OnRootPreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (_dialogOpen)
        {
            return;
        }

        bool ctrl = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control)
            .HasFlag(CoreVirtualKeyStates.Down);
        bool shift = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Shift)
            .HasFlag(CoreVirtualKeyStates.Down);

        if (!ctrl)
        {
            return;
        }

        if (shift)
        {
            switch (e.Key)
            {
                case VirtualKey.A:
                    e.Handled = true;
                    await HandleGlobalChangeAllAsync();
                    break;
                case VirtualKey.D:
                    e.Handled = true;
                    HandleGlobalDefaultPreset();
                    break;
                case VirtualKey.O:
                    e.Handled = true;
                    HandleGlobalAgentOsPreset();
                    break;
                case (VirtualKey)191: // OEM_2 ('/' / '?')
                    e.Handled = true;
                    await ShowShortcutsDialogAsync();
                    break;
            }
        }
        else
        {
            switch (e.Key)
            {
                case VirtualKey.S:
                    e.Handled = true;
                    HandleGlobalApply();
                    break;
                case VirtualKey.R:
                    e.Handled = true;
                    HandleGlobalReload();
                    break;
                case (VirtualKey)188: // OEM_COMMA (',')
                    e.Handled = true;
                    NavigateToSettings();
                    break;
            }
        }
    }

    private void HandleGlobalApply()
    {
        if (ContentFrame.Content is SystemFontsPage fontsPage)
        {
            fontsPage.ApplyCurrentFonts();
        }
        else
        {
            Session.ApplyToWindows();
        }
    }

    private void HandleGlobalReload()
    {
        if (ContentFrame.Content is SystemFontsPage fontsPage)
        {
            fontsPage.ReloadSystemFonts();
        }
        else
        {
            Session.LoadSystemFonts();
        }
    }

    private void HandleGlobalDefaultPreset()
    {
        if (ContentFrame.Content is SystemFontsPage fontsPage)
        {
            fontsPage.ApplyDefaultPreset();
        }
        else
        {
            Session.ApplyDefaultPreset();
        }
    }

    private void HandleGlobalAgentOsPreset()
    {
        if (ContentFrame.Content is SystemFontsPage fontsPage)
        {
            fontsPage.ApplyAgentOsPreset();
        }
        else
        {
            Session.ApplyAgentOsPreset();
        }
    }

    private async Task HandleGlobalChangeAllAsync()
    {
        if (ContentFrame.Content is SystemFontsPage fontsPage)
        {
            await fontsPage.OpenChangeAllDialogAsync();
            return;
        }

        FontSpec initial = Session.Elements.FirstOrDefault()?.Font ?? FontSpec.WindowsDefault;
        FontSpec? picked = await ShowFontPickerDialogAsync(Session.Loc.Get("select_font_all"), initial);
        if (picked is not null)
        {
            Session.ApplyFontToAll(picked);
        }
    }

    private void OnSystemColorValuesChanged(UISettings sender, object args)
    {
        DispatcherQueue?.TryEnqueue(() =>
        {
            if (_themeMode == AppThemeMode.System)
            {
                RootGrid.RequestedTheme = ElementTheme.Default;
            }
            UpdateTitleBarColors();
            EffectiveThemeChanged?.Invoke(this, EffectiveTheme);
        });
    }

    private static bool IsHighContrastEnabled()
    {
        try
        {
            return new AccessibilitySettings().HighContrast;
        }
        catch
        {
            return false;
        }
    }

    private bool IsSystemDarkTheme()
    {
        try
        {
            var bg = _uiSettings.GetColorValue(UIColorType.Background);
            return (bg.R + bg.G + bg.B) < 384;
        }
        catch
        {
            return RootGrid.ActualTheme == ElementTheme.Dark;
        }
    }

    private void UpdateTitleBarColors()
    {
        if (!AppWindowTitleBar.IsCustomizationSupported())
        {
            return;
        }

        var titleBar = AppWindow.TitleBar;
        if (IsHighContrastEnabled())
        {
            titleBar.ButtonForegroundColor = null;
            titleBar.ButtonHoverForegroundColor = null;
            titleBar.ButtonPressedForegroundColor = null;
            titleBar.ButtonInactiveForegroundColor = null;
            titleBar.ButtonHoverBackgroundColor = null;
            titleBar.ButtonPressedBackgroundColor = null;
            titleBar.ButtonBackgroundColor = null;
            titleBar.ButtonInactiveBackgroundColor = null;
            return;
        }

        bool isDark = EffectiveTheme == ElementTheme.Dark;
        titleBar.ButtonForegroundColor = isDark ? Colors.White : Colors.Black;
        titleBar.ButtonHoverForegroundColor = isDark ? Colors.White : Colors.Black;
        titleBar.ButtonPressedForegroundColor = isDark ? Colors.White : Colors.Black;
        titleBar.ButtonInactiveForegroundColor = isDark
            ? Windows.UI.Color.FromArgb(160, 255, 255, 255)
            : Windows.UI.Color.FromArgb(160, 0, 0, 0);
        titleBar.ButtonHoverBackgroundColor = isDark
            ? Windows.UI.Color.FromArgb(24, 255, 255, 255)
            : Windows.UI.Color.FromArgb(18, 0, 0, 0);
        titleBar.ButtonPressedBackgroundColor = isDark
            ? Windows.UI.Color.FromArgb(40, 255, 255, 255)
            : Windows.UI.Color.FromArgb(30, 0, 0, 0);
        titleBar.ButtonBackgroundColor = Colors.Transparent;
        titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
    }

    private void ConfigureWindowSizeAndPosition()
    {
        double scale = Win32FontMetricsService.GetScreenDpi() / 96.0;
        int targetWidth = (int)Math.Round(1120 * scale);
        int targetHeight = (int)Math.Round(740 * scale);

        var displayArea = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
        if (displayArea is not null)
        {
            var workArea = displayArea.WorkArea;
            int width = Math.Min(targetWidth, Math.Max(680, workArea.Width - 48));
            int height = Math.Min(targetHeight, Math.Max(580, workArea.Height - 48));
            AppWindow.Resize(new SizeInt32(width, height));

            int x = workArea.X + Math.Max(0, (workArea.Width - width) / 2);
            int y = workArea.Y + Math.Max(0, (workArea.Height - height) / 2);
            AppWindow.Move(new PointInt32(x, y));
        }
        else
        {
            AppWindow.Resize(new SizeInt32(targetWidth, targetHeight));
        }

        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = true;
            presenter.IsMaximizable = true;
            presenter.PreferredMinimumWidth = (int)Math.Round(380 * scale);
            presenter.PreferredMinimumHeight = (int)Math.Round(500 * scale);
        }
    }
}
