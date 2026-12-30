using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;
using Windows.UI.ViewManagement;
using Window11FontChanger.Services;

namespace Window11FontChanger;

public sealed partial class MainWindow : Window
{
    private readonly UISettings _uiSettings = new();
    private AppThemeMode _themeMode = AppThemeMode.System;

    public event EventHandler<ElementTheme>? EffectiveThemeChanged;

    public MainWindow()
    {
        InitializeComponent();

        Title = "Unifonts";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        string iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
        if (File.Exists(iconPath))
        {
            AppWindow.SetIcon(iconPath);
        }

        ConfigureWindowSizeAndPosition();

        _uiSettings.ColorValuesChanged += OnSystemColorValuesChanged;
        Closed += (_, _) => _uiSettings.ColorValuesChanged -= OnSystemColorValuesChanged;

        RootGrid.Loaded += (_, _) => UpdateTitleBarColors();
        RootGrid.ActualThemeChanged += (_, _) =>
        {
            UpdateTitleBarColors();
            EffectiveThemeChanged?.Invoke(this, EffectiveTheme);
        };

        RootFrame.Navigate(typeof(MainPage), this);
    }

    public AppThemeMode ThemeMode => _themeMode;

    public ElementTheme RequestedRootTheme => RootGrid.RequestedTheme;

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

    public static ElementTheme ToElementTheme(AppThemeMode mode) => mode switch
    {
        AppThemeMode.Dark => ElementTheme.Dark,
        AppThemeMode.Light => ElementTheme.Light,
        _ => ElementTheme.Default
    };

    public ElementTheme ResolveDialogTheme(AppThemeMode mode) => mode switch
    {
        AppThemeMode.Dark => ElementTheme.Dark,
        AppThemeMode.Light => ElementTheme.Light,
        _ => IsSystemDarkTheme() ? ElementTheme.Dark : ElementTheme.Light
    };

    public void SetThemeMode(AppThemeMode mode)
    {
        _themeMode = mode;
        RootGrid.RequestedTheme = ToElementTheme(mode);
        UpdateTitleBarColors();
        EffectiveThemeChanged?.Invoke(this, EffectiveTheme);
    }

    public void SetTitleText(string title)
    {
        Title = title;
        AppTitleBar.Title = title;
    }

    private void OnSystemColorValuesChanged(UISettings sender, object args)
    {
        if (_themeMode != AppThemeMode.System)
        {
            return;
        }

        DispatcherQueue?.TryEnqueue(() =>
        {
            // Re-sync title bar and notify surfaces when Windows switches Light/Dark
            RootGrid.RequestedTheme = ElementTheme.Default;
            UpdateTitleBarColors();
            EffectiveThemeChanged?.Invoke(this, EffectiveTheme);
        });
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
        int targetWidth = (int)Math.Round(1040 * scale);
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
            presenter.PreferredMinimumWidth = (int)Math.Round(540 * scale);
            presenter.PreferredMinimumHeight = (int)Math.Round(580 * scale);
        }
    }
}
