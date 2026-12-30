using System.Collections.ObjectModel;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using Windows.System;
using Windows.UI.Core;
using Window11FontChanger.Dialogs;
using Window11FontChanger.Models;
using Window11FontChanger.Services;

namespace Window11FontChanger;

public sealed partial class MainPage : Page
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

    private readonly LocalizationService _loc = new();
    private readonly ObservableCollection<FontElementItem> _elements = [];
    private readonly DispatcherTimer _statusAutoCloseTimer;
    private AppSettings _settings = new();
    private List<string>? _installedFonts;
    private MainWindow? _hostWindow;
    private bool _dialogOpen;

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
        if (_hostWindow is not null)
        {
            _hostWindow.EffectiveThemeChanged -= OnHostThemeChanged;
        }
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
        if (_hostWindow is not null)
        {
            _hostWindow.EffectiveThemeChanged -= OnHostThemeChanged;
        }

        _hostWindow = e.Parameter as MainWindow;
        if (_hostWindow is not null)
        {
            _hostWindow.EffectiveThemeChanged += OnHostThemeChanged;
        }
    }

    private void OnHostThemeChanged(object? sender, ElementTheme effectiveTheme)
    {
        SyncOverlayThemes();
    }

    private void OnPageLoaded(object sender, RoutedEventArgs e)
    {
        _settings = AppSettingsService.Load();
        _loc.CurrentLanguage = _settings.Language;

        _hostWindow?.SetThemeMode(_settings.ThemeMode);
        SyncOverlayThemes();

        string logoPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppLogo.png");
        if (File.Exists(logoPath))
        {
            LogoImage.Source = new BitmapImage(new Uri(logoPath));
        }

        LoadSystemFonts();
        ElementsListView.ItemsSource = _elements;
        if (_elements.Count > 0)
        {
            ElementsListView.SelectedIndex = 0;
        }

        ApplyHintsBarVisibility();
        ApplyLocalization();
        UpdateLivePreview();
        UpdateSyncStatus();
    }

    private ElementTheme CurrentDialogTheme =>
        _hostWindow?.ResolveDialogTheme(_settings.ThemeMode) ?? ActualTheme;

    private void SyncOverlayThemes()
    {
        ElementTheme requested = _hostWindow?.RequestedRootTheme ?? ElementTheme.Default;
        ShortcutHintsBar.RequestedTheme = requested;
    }

    private void ApplyHintsBarVisibility()
    {
        ShortcutHintsBar.Visibility = _settings.ShowShortcutHintsBar
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void LoadSystemFonts()
    {
        _elements.Clear();
        var currentFonts = Win32FontMetricsService.LoadCurrentFonts();
        foreach (string key in Win32FontMetricsService.ElementKeys)
        {
            var spec = currentFonts.TryGetValue(key, out var loaded) ? loaded : FontSpec.WindowsDefault;
            string glyph = ElementGlyphs.TryGetValue(key, out string? g) ? g : "\uE8D2";
            string displayName = _loc.Get(key);
            _elements.Add(new FontElementItem(
                key,
                displayName,
                _loc.Get($"desc_{key}"),
                glyph,
                spec,
                _loc.Format("tooltip_row_edit", displayName)));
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
        VersionBadgeText.Text = $"v{_loc.Get("version")}";
        SubtitleText.Text = _loc.Get("subtitle");

        // Header utility button (Shortcuts)
        AutomationProperties.SetName(ShortcutsButton, _loc.Get("a11y_shortcuts"));
        ToolTipService.SetToolTip(ShortcutsButton, _loc.Get("tooltip_shortcuts"));

        // Action Toolbar
        AgentOsButton.Label = _loc.Get("btn_agentos");
        DefaultButton.Label = _loc.Get("btn_default");
        ChangeAllButton.Label = _loc.Get("btn_change_all");
        ChangeSelectedButton.Label = _loc.Get("btn_change");
        ReloadButton.Label = _loc.Get("btn_reload");
        ApplyButtonText.Text = _loc.Get("btn_apply");
        AutomationProperties.SetName(ApplyButton, _loc.Get("a11y_apply"));

        // Elements List Header
        ElementColumnHeader.Text = _loc.Get("col_element");
        FontColumnHeader.Text = _loc.Get("col_font");
        ElementsCountBadgeText.Text = _loc.Format("elements_count", _elements.Count);

        // Live Inspector Card
        LivePreviewBadgeText.Text = _loc.Get("live_preview_label");
        PreviewChangeButtonText.Text = _loc.Get("btn_change");
        SpecFamilyLabel.Text = _loc.Get("spec_family");
        SpecSizeLabel.Text = _loc.Get("spec_size");
        SpecStyleLabel.Text = _loc.Get("spec_style");
        PreviewEnLabel.Text = _loc.Get("preview_en_label");
        PreviewKmLabel.Text = _loc.Get("preview_km_label");
        LivePreviewEnText.Text = _loc.Get("preview_sample_en");
        LivePreviewKmText.Text = _loc.Get("preview_sample_km");
        InspectorTipText.Text = _loc.Get("inspector_tip");

        // Rounded Shortcut Hints Bar
        HintPickText.Text = _loc.Get("hint_pick");
        HintApplyText.Text = _loc.Get("hint_apply");
        HintAllText.Text = _loc.Get("hint_all");
        HintSettingsText.Text = _loc.Get("hint_settings");
        HintShortcutsText.Text = _loc.Get("hint_shortcuts");
        HintHideText.Text = _loc.Get("hint_hide");
        HintsCopyrightText.Text = $"v{_loc.Get("version")} · {_loc.Get("footer_copyright")}";
        AutomationProperties.SetName(HideHintsBarButton, _loc.Get("a11y_hide_hints"));
        ToolTipService.SetToolTip(HideHintsBarButton, $"{_loc.Get("btn_hide_hints")} (Ctrl+Shift+H)");

        bool isKhmer = _loc.CurrentLanguage == AppLanguage.Khmer;
        FontFamily = isKhmer
            ? new FontFamily("AgentosUI, Leelawadee UI, Segoe UI Variable, Segoe UI")
            : new FontFamily("Segoe UI Variable, Segoe UI");

        foreach (var item in _elements)
        {
            string displayName = _loc.Get(item.Key);
            item.DisplayName = displayName;
            item.Description = _loc.Get($"desc_{item.Key}");
            item.EditTooltip = _loc.Format("tooltip_row_edit", displayName);
        }

        UpdateLivePreview();
        UpdateSyncStatus();
    }

    private void UpdateLivePreview()
    {
        if (ElementsListView.SelectedItem is not FontElementItem selected)
        {
            PreviewChangeButton.IsEnabled = false;
            return;
        }

        PreviewChangeButton.IsEnabled = true;
        PreviewElementTitle.Text = selected.DisplayName;
        PreviewElementDesc.Text = selected.Description;

        SpecFamilyValue.Text = selected.Font.Family;
        SpecSizeValue.Text = $"{selected.Font.PointSize} pt";

        string weightText = selected.Font.Weight switch
        {
            <= 300 => _loc.Get("weight_light"),
            >= 700 => _loc.Get("weight_bold"),
            >= 600 => _loc.Get("weight_semibold"),
            _ => _loc.Get("weight_regular")
        };
        SpecStyleValue.Text = selected.Font.IsItalic
            ? $"{weightText} · {_loc.Get("font_italic")}"
            : weightText;

        var fontFamily = selected.PreviewFontFamily;
        var fontWeight = selected.PreviewFontWeight;
        var fontStyle = selected.PreviewFontStyle;
        double previewDipSize = Math.Clamp(selected.Font.PointSize * 96.0 / 72.0, 13, 24);

        LivePreviewEnText.FontFamily = fontFamily;
        LivePreviewEnText.FontWeight = fontWeight;
        LivePreviewEnText.FontStyle = fontStyle;
        LivePreviewEnText.FontSize = previewDipSize;

        LivePreviewKmText.FontFamily = fontFamily;
        LivePreviewKmText.FontWeight = fontWeight;
        LivePreviewKmText.FontStyle = fontStyle;
        LivePreviewKmText.FontSize = previewDipSize;
        LivePreviewKmText.LineHeight = Math.Round(previewDipSize * _settings.KhmerLineHeight, 1);

        var coverage = Win32FontMetricsService.CheckKhmerGlyphCoverage(selected.Font.Family);
        if (coverage.IsComplete)
        {
            InspectorGlyphInfoBar.Severity = InfoBarSeverity.Success;
            InspectorGlyphInfoBar.Title = _loc.Get("glyph_ok_title");
            InspectorGlyphInfoBar.Message = _loc.Format("glyph_ok_msg", coverage.FontFamily);
        }
        else
        {
            InspectorGlyphInfoBar.Severity = InfoBarSeverity.Informational;
            InspectorGlyphInfoBar.Title = _loc.Get("glyph_warn_title");
            InspectorGlyphInfoBar.Message = _loc.Format("glyph_warn_msg", coverage.FontFamily);
        }
    }

    private void UpdateSyncStatus()
    {
        int pendingCount = _elements.Count(item => item.IsModified);
        if (pendingCount > 0)
        {
            SyncStatusText.Text = _loc.Format("unsaved_changes", pendingCount);
            VisualStateManager.GoToState(this, "PendingChangesState", false);
        }
        else
        {
            SyncStatusText.Text = _loc.Get("all_synced");
            VisualStateManager.GoToState(this, "SyncedState", false);
        }
    }

    private async void OnPagePreviewKeyDown(object sender, KeyRoutedEventArgs e)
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
                case VirtualKey.H:
                    e.Handled = true;
                    ToggleHintsBar();
                    break;
                case VirtualKey.A:
                    e.Handled = true;
                    await OpenChangeAllDialogAsync();
                    break;
                case VirtualKey.D:
                    e.Handled = true;
                    ApplyDefaultPreset();
                    break;
                case VirtualKey.O:
                    e.Handled = true;
                    ApplyAgentOsPreset();
                    break;
                case (VirtualKey)191: // OEM_2 ('/' / '?')
                    e.Handled = true;
                    await OpenShortcutsDialogAsync();
                    break;
            }
        }
        else
        {
            switch (e.Key)
            {
                case VirtualKey.S:
                    e.Handled = true;
                    ApplyCurrentFonts();
                    break;
                case VirtualKey.R:
                    e.Handled = true;
                    ReloadSystemFonts();
                    break;
                case (VirtualKey)188: // OEM_COMMA (',')
                    e.Handled = true;
                    await OpenSettingsDialogAsync();
                    break;
            }
        }
    }

    private void ToggleHintsBar()
    {
        _settings.ShowShortcutHintsBar = !_settings.ShowShortcutHintsBar;
        AppSettingsService.Save(_settings);
        ApplyHintsBarVisibility();
    }

    private void OnHideHintsBarClick(object sender, RoutedEventArgs e)
    {
        _settings.ShowShortcutHintsBar = false;
        AppSettingsService.Save(_settings);
        ApplyHintsBarVisibility();
    }

    private async void OnOpenShortcutsClick(object sender, RoutedEventArgs e)
    {
        await OpenShortcutsDialogAsync();
    }

    private async void OnHintsSettingsTapped(object sender, TappedRoutedEventArgs e)
    {
        await OpenSettingsDialogAsync();
    }

    private async void OnHintsShortcutsTapped(object sender, TappedRoutedEventArgs e)
    {
        await OpenShortcutsDialogAsync();
    }

    private async Task OpenSettingsDialogAsync()
    {
        if (_dialogOpen)
        {
            return;
        }

        _dialogOpen = true;
        try
        {
            string activeFont = (ElementsListView.SelectedItem as FontElementItem)?.Font.Family ?? "AgentosUI";
            Func<AppThemeMode, ElementTheme> resolver = mode =>
                _hostWindow?.ResolveDialogTheme(mode) ?? MainWindow.ToElementTheme(mode);

            var dialog = new SettingsDialog(
                _settings,
                activeFont,
                resolver,
                XamlRoot,
                CurrentDialogTheme);

            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                _settings = dialog.ResultSettings.Clone();
                _loc.CurrentLanguage = _settings.Language;
                AppSettingsService.Save(_settings);

                _hostWindow?.SetThemeMode(_settings.ThemeMode);
                SyncOverlayThemes();
                ApplyHintsBarVisibility();
                ApplyLocalization();
            }
        }
        finally
        {
            _dialogOpen = false;
        }
    }

    private async Task OpenShortcutsDialogAsync()
    {
        if (_dialogOpen)
        {
            return;
        }

        _dialogOpen = true;
        try
        {
            var dialog = new ShortcutsDialog(_loc, XamlRoot, CurrentDialogTheme);
            await dialog.ShowAsync();
        }
        finally
        {
            _dialogOpen = false;
        }
    }

    private void OnElementsSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ChangeSelectedButton.IsEnabled = ElementsListView.SelectedItem is FontElementItem;
        UpdateLivePreview();
    }

    private async void OnElementDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        await OpenFontPickerForSelectedAsync();
    }

    private async void OnElementsListKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            e.Handled = true;
            await OpenFontPickerForSelectedAsync();
        }
    }

    private async void OnChangeSelectedClick(object sender, RoutedEventArgs e)
    {
        await OpenFontPickerForSelectedAsync();
    }

    private async void OnRowEditClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: FontElementItem item })
        {
            ElementsListView.SelectedItem = item;
            await OpenFontPickerForItemAsync(item);
        }
    }

    private async Task OpenFontPickerForSelectedAsync()
    {
        if (ElementsListView.SelectedItem is not FontElementItem selected)
        {
            ShowStatus(InfoBarSeverity.Informational, _loc.Get("info_title"), _loc.Get("info_select"));
            return;
        }

        await OpenFontPickerForItemAsync(selected);
    }

    private async Task OpenFontPickerForItemAsync(FontElementItem target)
    {
        if (_dialogOpen)
        {
            return;
        }

        _dialogOpen = true;
        try
        {
            var dialog = new FontPickerDialog(
                _loc.Format("select_font_for", target.DisplayName),
                target.Font,
                EnsureInstalledFonts(),
                _loc,
                _settings.KhmerLineHeight,
                XamlRoot,
                CurrentDialogTheme);

            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                target.Font = dialog.SelectedFont;
                UpdateLivePreview();
                UpdateSyncStatus();
                CloseStatus();
            }
        }
        finally
        {
            _dialogOpen = false;
        }
    }

    private void OnDefaultClick(object sender, RoutedEventArgs e) => ApplyDefaultPreset();

    private void ApplyDefaultPreset()
    {
        foreach (var item in _elements)
        {
            item.Font = FontSpec.WindowsDefault;
        }

        UpdateLivePreview();
        UpdateSyncStatus();
        ShowStatus(
            InfoBarSeverity.Informational,
            _loc.Get("btn_default"),
            $"{FontSpec.WindowsDefault.FormatDisplay()} — {_loc.Get("btn_apply")}");
    }

    private async void OnChangeAllClick(object sender, RoutedEventArgs e) => await OpenChangeAllDialogAsync();

    private async Task OpenChangeAllDialogAsync()
    {
        if (_dialogOpen)
        {
            return;
        }

        _dialogOpen = true;
        try
        {
            FontSpec initial = (ElementsListView.SelectedItem as FontElementItem)?.Font ?? FontSpec.WindowsDefault;

            var dialog = new FontPickerDialog(
                _loc.Get("select_font_all"),
                initial,
                EnsureInstalledFonts(),
                _loc,
                _settings.KhmerLineHeight,
                XamlRoot,
                CurrentDialogTheme);

            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                foreach (var item in _elements)
                {
                    item.Font = dialog.SelectedFont;
                }

                UpdateLivePreview();
                UpdateSyncStatus();
                CloseStatus();
            }
        }
        finally
        {
            _dialogOpen = false;
        }
    }

    private void OnAgentOsClick(object sender, RoutedEventArgs e) => ApplyAgentOsPreset();

    private void ApplyAgentOsPreset()
    {
        foreach (var item in _elements)
        {
            item.Font = FontSpec.AgentOsPreset with { PointSize = item.Font.PointSize };
        }

        UpdateLivePreview();
        UpdateSyncStatus();
        ShowStatus(
            InfoBarSeverity.Informational,
            _loc.Get("btn_agentos"),
            $"{FontSpec.AgentOsPreset.Family} — {_loc.Get("btn_apply")}");
    }

    private void OnReloadClick(object sender, RoutedEventArgs e) => ReloadSystemFonts();

    private void ReloadSystemFonts()
    {
        int selectedIndex = ElementsListView.SelectedIndex;
        LoadSystemFonts();
        if (_elements.Count > 0)
        {
            ElementsListView.SelectedIndex = Math.Clamp(selectedIndex, 0, _elements.Count - 1);
        }

        UpdateLivePreview();
        UpdateSyncStatus();
        ShowStatus(InfoBarSeverity.Informational, _loc.Get("reloaded_title"), _loc.Get("reloaded_msg"));
    }

    private void OnApplyClick(object sender, RoutedEventArgs e) => ApplyCurrentFonts();

    private void ApplyCurrentFonts()
    {
        var fontMap = _elements.ToDictionary(item => item.Key, item => item.Font, StringComparer.Ordinal);
        bool ok = Win32FontMetricsService.ApplyAllFonts(fontMap);

        if (ok)
        {
            foreach (var item in _elements)
            {
                item.MarkAsApplied();
            }

            UpdateSyncStatus();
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
