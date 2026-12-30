using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using Windows.System;
using Window11FontChanger.Models;
using Window11FontChanger.Services;

namespace Window11FontChanger.Pages;

public sealed partial class SystemFontsPage : Page
{
    private readonly DispatcherTimer _statusAutoCloseTimer;
    private MainWindow? _hostWindow;
    private FontSessionService? _session;

    public SystemFontsPage()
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

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        UnsubscribeSession();
        _hostWindow = e.Parameter as MainWindow;
        _session = _hostWindow?.Session;
        SubscribeSession();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        UnsubscribeSession();
    }

    private void SubscribeSession()
    {
        if (_session is null)
        {
            return;
        }

        _session.LocalizationChanged += OnSessionLocalizationChanged;
        _session.KhmerLineHeightChanged += OnSessionKhmerLineHeightChanged;
        _session.UiTypographyChanged += OnSessionUiTypographyChanged;
        _session.FontsStateChanged += OnSessionFontsStateChanged;
    }

    private void UnsubscribeSession()
    {
        if (_session is null)
        {
            return;
        }

        _session.LocalizationChanged -= OnSessionLocalizationChanged;
        _session.KhmerLineHeightChanged -= OnSessionKhmerLineHeightChanged;
        _session.UiTypographyChanged -= OnSessionUiTypographyChanged;
        _session.FontsStateChanged -= OnSessionFontsStateChanged;
    }

    private void OnPageLoaded(object sender, RoutedEventArgs e)
    {
        if (_session is null)
        {
            return;
        }

        ElementsListView.ItemsSource = _session.Elements;
        if (ElementsListView.SelectedIndex < 0 && _session.Elements.Count > 0)
        {
            ElementsListView.SelectedIndex = 0;
        }

        ApplyScrollOwnership(LayoutStates.CurrentState == NarrowState);
        ApplyLocalization();
        UpdateLivePreview();
        UpdateSyncStatus();
    }

    private void OnPageUnloaded(object sender, RoutedEventArgs e)
    {
        _statusAutoCloseTimer.Stop();
    }

    private void OnLayoutStateChanged(object sender, VisualStateChangedEventArgs e)
    {
        ApplyScrollOwnership(e.NewState == NarrowState);
    }

    private void ApplyScrollOwnership(bool isNarrow)
    {
        if (isNarrow)
        {
            PageScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            PageScrollViewer.VerticalScrollMode = ScrollMode.Enabled;
            ScrollViewer.SetVerticalScrollMode(ElementsListView, ScrollMode.Disabled);
            ScrollViewer.SetVerticalScrollBarVisibility(ElementsListView, ScrollBarVisibility.Disabled);
            InspectorScrollViewer.VerticalScrollMode = ScrollMode.Disabled;
            InspectorScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
        }
        else
        {
            PageScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            PageScrollViewer.VerticalScrollMode = ScrollMode.Disabled;
            ScrollViewer.SetVerticalScrollMode(ElementsListView, ScrollMode.Auto);
            ScrollViewer.SetVerticalScrollBarVisibility(ElementsListView, ScrollBarVisibility.Auto);
            InspectorScrollViewer.VerticalScrollMode = ScrollMode.Auto;
            InspectorScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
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

    private void OnSessionLocalizationChanged(object? sender, EventArgs e) => ApplyLocalization();

    private void OnSessionKhmerLineHeightChanged(object? sender, EventArgs e) => UpdateLivePreview();

    private void OnSessionUiTypographyChanged(object? sender, EventArgs e)
    {
        if (_session is null)
        {
            return;
        }

        FontFamily = _session.GetUiFontFamily();
        FontSize = _session.GetUiFontDipSize();
        UpdateLivePreview();
    }

    private void OnSessionFontsStateChanged(object? sender, EventArgs e)
    {
        if (ElementsListView.SelectedIndex < 0 && _session is not null && _session.Elements.Count > 0)
        {
            ElementsListView.SelectedIndex = 0;
        }

        UpdateLivePreview();
        UpdateSyncStatus();
    }

    private void ApplyLocalization()
    {
        if (_session is null)
        {
            return;
        }

        var loc = _session.Loc;
        FontFamily = _session.GetUiFontFamily();
        FontSize = _session.GetUiFontDipSize();

        PageTitleText.Text = loc.Get("nav_system_fonts");
        SubtitleText.Text = loc.Get("subtitle");

        AgentOsButton.Label = loc.Get("btn_agentos");
        DefaultButton.Label = loc.Get("btn_default");
        ChangeAllButton.Label = loc.Get("btn_change_all");
        ChangeSelectedButton.Label = loc.Get("btn_change");
        ReloadButton.Label = loc.Get("btn_reload");
        ApplyButtonText.Text = loc.Get("btn_apply");
        AutomationProperties.SetName(ApplyButton, loc.Get("a11y_apply"));

        ElementColumnHeader.Text = loc.Get("col_element");
        ElementsCountText.Text = loc.Format("elements_count", _session.Elements.Count);

        LivePreviewBadgeText.Text = loc.Get("live_preview_label");
        PreviewChangeButtonText.Text = loc.Get("btn_change");
        SpecFamilyLabel.Text = loc.Get("spec_family");
        SpecSizeLabel.Text = loc.Get("spec_size");
        SpecStyleLabel.Text = loc.Get("spec_style");
        PreviewEnLabel.Text = loc.Get("preview_en_label");
        PreviewKmLabel.Text = loc.Get("preview_km_label");
        LivePreviewEnText.Text = loc.Get("preview_sample_en");
        LivePreviewKmText.Text = loc.Get("preview_sample_km");
        InspectorTipText.Text = loc.Get("inspector_tip");

        UpdateLivePreview();
        UpdateSyncStatus();
    }

    private void UpdateLivePreview()
    {
        if (_session is null || ElementsListView.SelectedItem is not FontElementItem selected)
        {
            PreviewChangeButton.IsEnabled = false;
            return;
        }

        var loc = _session.Loc;
        PreviewChangeButton.IsEnabled = true;
        PreviewElementTitle.Text = selected.DisplayName;
        PreviewElementDesc.Text = selected.Description;

        SpecFamilyValue.Text = selected.Font.Family;
        SpecSizeValue.Text = $"{selected.Font.PointSize} pt";

        string weightText = _session.FormatWeight(selected.Font.Weight);
        SpecStyleValue.Text = selected.Font.IsItalic
            ? $"{weightText} · {loc.Get("font_italic")}"
            : weightText;

        var fontFamily = selected.PreviewFontFamily;
        var fontWeight = selected.PreviewFontWeight;
        var fontStyle = selected.PreviewFontStyle;
        double previewDipSize = Math.Clamp(selected.Font.PointSize * 96.0 / 72.0, 13, 24);

        LivePreviewEnText.FontFamily = fontFamily;
        LivePreviewEnText.FontWeight = fontWeight;
        LivePreviewEnText.FontStyle = fontStyle;
        LivePreviewEnText.FontSize = previewDipSize;
        LivePreviewEnText.LineHeight = _session.GetUiLineHeight(previewDipSize);

        LivePreviewKmText.FontFamily = fontFamily;
        LivePreviewKmText.FontWeight = fontWeight;
        LivePreviewKmText.FontStyle = fontStyle;
        LivePreviewKmText.FontSize = previewDipSize;
        LivePreviewKmText.LineHeight = _session.GetUiLineHeight(previewDipSize);

        var coverage = Win32FontMetricsService.CheckKhmerGlyphCoverage(selected.Font.Family);
        if (coverage.IsComplete)
        {
            InspectorGlyphInfoBar.Severity = InfoBarSeverity.Success;
            InspectorGlyphInfoBar.Title = loc.Get("glyph_ok_title");
            InspectorGlyphInfoBar.Message = loc.Format("glyph_ok_msg", coverage.FontFamily);
        }
        else
        {
            InspectorGlyphInfoBar.Severity = InfoBarSeverity.Informational;
            InspectorGlyphInfoBar.Title = loc.Get("glyph_warn_title");
            InspectorGlyphInfoBar.Message = loc.Format("glyph_warn_msg", coverage.FontFamily);
        }
    }

    private void UpdateSyncStatus()
    {
        if (_session is null)
        {
            return;
        }

        int pendingCount = _session.PendingChangesCount;
        if (pendingCount > 0)
        {
            SyncStatusText.Text = _session.Loc.Format("unsaved_changes", pendingCount);
            VisualStateManager.GoToState(this, "PendingChangesState", false);
        }
        else
        {
            SyncStatusText.Text = _session.Loc.Get("all_synced");
            VisualStateManager.GoToState(this, "SyncedState", false);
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
        if (_session is null)
        {
            return;
        }

        if (ElementsListView.SelectedItem is not FontElementItem selected)
        {
            ShowStatus(InfoBarSeverity.Informational, _session.Loc.Get("info_title"), _session.Loc.Get("info_select"));
            return;
        }

        await OpenFontPickerForItemAsync(selected);
    }

    private async Task OpenFontPickerForItemAsync(FontElementItem target)
    {
        if (_hostWindow is null || _session is null)
        {
            return;
        }

        FontSpec? picked = await _hostWindow.ShowFontPickerDialogAsync(
            _session.Loc.Format("select_font_for", target.DisplayName),
            target.Font);

        if (picked is not null)
        {
            _session.SetElementFont(target, picked);
            CloseStatus();
        }
    }

    private void OnDefaultClick(object sender, RoutedEventArgs e) => ApplyDefaultPreset();

    public void ApplyDefaultPreset()
    {
        if (_session is null)
        {
            return;
        }

        _session.ApplyDefaultPreset();
        ShowStatus(
            InfoBarSeverity.Informational,
            _session.Loc.Get("btn_default"),
            $"{FontSpec.WindowsDefault.FormatDisplay()} — {_session.Loc.Get("btn_apply")}");
    }

    private async void OnChangeAllClick(object sender, RoutedEventArgs e) => await OpenChangeAllDialogAsync();

    public async Task OpenChangeAllDialogAsync()
    {
        if (_hostWindow is null || _session is null)
        {
            return;
        }

        FontSpec initial = (ElementsListView.SelectedItem as FontElementItem)?.Font ?? FontSpec.WindowsDefault;
        FontSpec? picked = await _hostWindow.ShowFontPickerDialogAsync(
            _session.Loc.Get("select_font_all"),
            initial);

        if (picked is not null)
        {
            _session.ApplyFontToAll(picked);
            CloseStatus();
        }
    }

    private void OnAgentOsClick(object sender, RoutedEventArgs e) => ApplyAgentOsPreset();

    public void ApplyAgentOsPreset()
    {
        if (_session is null)
        {
            return;
        }

        _session.ApplyAgentOsPreset();
        ShowStatus(
            InfoBarSeverity.Informational,
            _session.Loc.Get("btn_agentos"),
            $"{FontSpec.AgentOsPreset.Family} — {_session.Loc.Get("btn_apply")}");
    }

    private void OnReloadClick(object sender, RoutedEventArgs e) => ReloadSystemFonts();

    public void ReloadSystemFonts()
    {
        if (_session is null)
        {
            return;
        }

        int selectedIndex = ElementsListView.SelectedIndex;
        _session.LoadSystemFonts();
        if (_session.Elements.Count > 0)
        {
            ElementsListView.SelectedIndex = Math.Clamp(selectedIndex, 0, _session.Elements.Count - 1);
        }

        ShowStatus(InfoBarSeverity.Informational, _session.Loc.Get("reloaded_title"), _session.Loc.Get("reloaded_msg"));
    }

    private void OnApplyClick(object sender, RoutedEventArgs e) => ApplyCurrentFonts();

    public void ApplyCurrentFonts()
    {
        if (_session is null)
        {
            return;
        }

        bool ok = _session.ApplyToWindows();
        if (ok)
        {
            ShowStatus(InfoBarSeverity.Success, _session.Loc.Get("success"), _session.Loc.Get("success_msg"));
        }
        else
        {
            ShowStatus(InfoBarSeverity.Error, _session.Loc.Get("error"), _session.Loc.Get("error_msg"));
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
