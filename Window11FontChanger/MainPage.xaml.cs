using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using Window11FontChanger.Dialogs;
using Window11FontChanger.Models;
using Window11FontChanger.Services;

namespace Window11FontChanger;

public sealed partial class MainPage : Page
{
    private readonly LocalizationService _loc = new();
    private readonly ObservableCollection<FontElementItem> _elements = [];
    private readonly DispatcherTimer _statusAutoCloseTimer;
    private List<string>? _installedFonts;
    private MainWindow? _hostWindow;
    private ElementTheme _currentTheme = ElementTheme.Light;

    public MainPage()
    {
        InitializeComponent();

        _statusAutoCloseTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(5)
        };
        _statusAutoCloseTimer.Tick += OnStatusAutoCloseTick;

        Loaded += OnPageLoaded;
        Unloaded += OnPageUnloaded;
    }

    private void OnPageUnloaded(object sender, RoutedEventArgs e)
    {
        _statusAutoCloseTimer.Stop();
    }

    private void OnStatusAutoCloseTick(object? sender, object e)
    {
        _statusAutoCloseTimer.Stop();
        StatusInfoBar.IsOpen = false;
    }

    private void OnStatusInfoBarClosed(InfoBar sender, InfoBarClosedEventArgs args)
    {
        _statusAutoCloseTimer.Stop();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _hostWindow = e.Parameter as MainWindow;
    }

    private void OnPageLoaded(object sender, RoutedEventArgs e)
    {
        _currentTheme = _hostWindow?.CurrentTheme ?? ActualTheme;
        LoadSystemFonts();
        ElementsListView.ItemsSource = _elements;
        if (_elements.Count > 0)
        {
            ElementsListView.SelectedIndex = 0;
        }

        UpdateThemeVisuals();
        ApplyLocalization();
    }

    private void LoadSystemFonts()
    {
        _elements.Clear();
        var currentFonts = Win32FontMetricsService.LoadCurrentFonts();
        foreach (string key in Win32FontMetricsService.ElementKeys)
        {
            var spec = currentFonts.TryGetValue(key, out var loaded) ? loaded : FontSpec.WindowsDefault;
            _elements.Add(new FontElementItem(key, _loc.Get(key), spec));
        }
    }

    private IReadOnlyList<string> EnsureInstalledFonts()
    {
        _installedFonts ??= Win32FontMetricsService.GetInstalledFontFamilies();
        return _installedFonts;
    }

    private void ApplyLocalization()
    {
        string windowTitle = _loc.Get("window_title");
        _hostWindow?.SetTitleText(windowTitle);

        TitleText.Text = windowTitle;
        SubtitleText.Text = _loc.Get("subtitle");

        DefaultButton.Label = _loc.Get("btn_default");
        ChangeAllButton.Label = _loc.Get("btn_change_all");
        AgentOsButton.Label = _loc.Get("btn_agentos");
        ChangeSelectedButton.Label = _loc.Get("btn_change");
        ApplyButtonText.Text = _loc.Get("btn_apply");

        ElementColumnHeader.Text = _loc.Get("col_element");
        FontColumnHeader.Text = _loc.Get("col_font");

        HintText.Text = _loc.Get("hint_double_click");
        FooterLeftText.Text = _loc.Get("footer_creator");
        FooterRightText.Text = $"v{_loc.Get("version")} · {_loc.Get("footer_copyright")}";

        bool isKhmer = _loc.CurrentLanguage == AppLanguage.Khmer;
        LanguageButtonText.Text = isKhmer ? "ខ្មែរ" : "EN";
        string langName = isKhmer ? _loc.Get("khmer") : _loc.Get("english");
        ToolTipService.SetToolTip(LanguageButton, _loc.Format("lang_tooltip", langName));

        FontFamily uiFont = isKhmer
            ? new FontFamily("Leelawadee UI, Segoe UI Variable, Segoe UI")
            : new FontFamily("Segoe UI Variable, Segoe UI");
        FontFamily = uiFont;

        foreach (var item in _elements)
        {
            item.DisplayName = _loc.Get(item.Key);
        }

        UpdateThemeTooltip();
    }

    private void UpdateThemeVisuals()
    {
        bool isDark = _currentTheme == ElementTheme.Dark;
        ThemeIcon.Glyph = isDark ? "\uE706" : "\uE708"; // Sun in dark mode, Moon in light mode

        string logoPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppLogo.png");
        if (File.Exists(logoPath))
        {
            LogoImage.Source = new BitmapImage(new Uri(logoPath));
        }

        UpdateThemeTooltip();
    }

    private void UpdateThemeTooltip()
    {
        bool isDark = _currentTheme == ElementTheme.Dark;
        ToolTipService.SetToolTip(
            ThemeButton,
            _loc.Get(isDark ? "theme_tooltip_dark" : "theme_tooltip_light"));
    }

    private void OnToggleThemeClick(object sender, RoutedEventArgs e)
    {
        _currentTheme = _currentTheme == ElementTheme.Dark ? ElementTheme.Light : ElementTheme.Dark;
        _hostWindow?.SetRequestedTheme(_currentTheme);
        UpdateThemeVisuals();
    }

    private void OnToggleLanguageClick(object sender, RoutedEventArgs e)
    {
        _loc.Toggle();
        ApplyLocalization();
    }

    private void OnElementsSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ChangeSelectedButton.IsEnabled = ElementsListView.SelectedItem is FontElementItem;
    }

    private async void OnElementDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        await OpenFontPickerForSelectedAsync();
    }

    private async void OnChangeSelectedClick(object sender, RoutedEventArgs e)
    {
        await OpenFontPickerForSelectedAsync();
    }

    private async Task OpenFontPickerForSelectedAsync()
    {
        if (ElementsListView.SelectedItem is not FontElementItem selected)
        {
            ShowStatus(InfoBarSeverity.Informational, _loc.Get("info_title"), _loc.Get("info_select"));
            return;
        }

        var dialog = new FontPickerDialog(
            _loc.Format("select_font_for", selected.DisplayName),
            selected.Font,
            EnsureInstalledFonts(),
            _loc,
            XamlRoot,
            _currentTheme);

        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
        {
            selected.Font = dialog.SelectedFont;
            CloseStatus();
        }
    }

    private void OnDefaultClick(object sender, RoutedEventArgs e)
    {
        foreach (var item in _elements)
        {
            item.Font = FontSpec.WindowsDefault;
        }

        ShowStatus(
            InfoBarSeverity.Informational,
            _loc.Get("btn_default"),
            $"{FontSpec.WindowsDefault.FormatDisplay()} — {_loc.Get("btn_apply")}");
    }

    private async void OnChangeAllClick(object sender, RoutedEventArgs e)
    {
        FontSpec initial = (ElementsListView.SelectedItem as FontElementItem)?.Font ?? FontSpec.WindowsDefault;

        var dialog = new FontPickerDialog(
            _loc.Get("select_font_all"),
            initial,
            EnsureInstalledFonts(),
            _loc,
            XamlRoot,
            _currentTheme);

        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
        {
            foreach (var item in _elements)
            {
                item.Font = dialog.SelectedFont;
            }
            CloseStatus();
        }
    }

    private void OnAgentOsClick(object sender, RoutedEventArgs e)
    {
        foreach (var item in _elements)
        {
            item.Font = FontSpec.AgentOsPreset with { PointSize = item.Font.PointSize };
        }

        ShowStatus(
            InfoBarSeverity.Informational,
            _loc.Get("btn_agentos"),
            $"{FontSpec.AgentOsPreset.Family} — {_loc.Get("btn_apply")}");
    }

    private void OnApplyClick(object sender, RoutedEventArgs e)
    {
        var fontMap = _elements.ToDictionary(item => item.Key, item => item.Font, StringComparer.Ordinal);
        bool ok = Win32FontMetricsService.ApplyAllFonts(fontMap);

        if (ok)
        {
            ShowStatus(InfoBarSeverity.Success, _loc.Get("success"), _loc.Get("success_msg"));
        }
        else
        {
            ShowStatus(InfoBarSeverity.Error, _loc.Get("error"), _loc.Get("error_msg"));
        }
    }

    private void ShowStatus(InfoBarSeverity severity, string title, string message)
    {
        _statusAutoCloseTimer.Stop();
        StatusInfoBar.Severity = severity;
        StatusInfoBar.Title = title;
        StatusInfoBar.Message = message;
        StatusInfoBar.IsOpen = true;
        _statusAutoCloseTimer.Start();
    }

    private void CloseStatus()
    {
        _statusAutoCloseTimer.Stop();
        StatusInfoBar.IsOpen = false;
    }
}
