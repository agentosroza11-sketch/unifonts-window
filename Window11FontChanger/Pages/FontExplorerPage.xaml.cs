using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Window11FontChanger.Models;
using Window11FontChanger.Services;

namespace Window11FontChanger.Pages;

public sealed partial class FontExplorerPage : Page
{
    private MainWindow? _hostWindow;
    private FontSessionService? _session;
    private IReadOnlyList<FontFamilyItem> _allFonts = [];
    private string _selectedFamily = "Segoe UI";
    private bool _isInitialized;

    public FontExplorerPage()
    {
        InitializeComponent();
        Loaded += OnPageLoaded;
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
    }

    private async void OnPageLoaded(object sender, RoutedEventArgs e)
    {
        if (_session is null)
        {
            return;
        }

        if (!_isInitialized)
        {
            PopulateWeightCombo();
            _isInitialized = true;
        }

        ApplyScrollOwnership(LayoutStates.CurrentState == NarrowState);
        ApplyLocalization();

        if (_allFonts.Count == 0)
        {
            LoadingRing.IsActive = true;
            LoadingRing.Visibility = Visibility.Visible;

            _allFonts = await _session.GetInstalledFontsAsync();

            LoadingRing.IsActive = false;
            LoadingRing.Visibility = Visibility.Collapsed;

            string preferred = _session.Elements.FirstOrDefault()?.Font.Family ?? "Segoe UI";
            _selectedFamily = preferred;
            ApplyFilter();
        }
        else
        {
            UpdatePreview();
        }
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
            PreviewScrollViewer.VerticalScrollMode = ScrollMode.Disabled;
            PreviewScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
        }
        else
        {
            PageScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            PageScrollViewer.VerticalScrollMode = ScrollMode.Disabled;
            PreviewScrollViewer.VerticalScrollMode = ScrollMode.Auto;
            PreviewScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        }
    }

    private void PopulateWeightCombo()
    {
        WeightCombo.Items.Clear();
        WeightCombo.Items.Add(new ComboBoxItem { Tag = 300 });
        WeightCombo.Items.Add(new ComboBoxItem { Tag = 400 });
        WeightCombo.Items.Add(new ComboBoxItem { Tag = 600 });
        WeightCombo.Items.Add(new ComboBoxItem { Tag = 700 });
        WeightCombo.SelectedIndex = 1;
    }

    private void OnSessionLocalizationChanged(object? sender, EventArgs e) => ApplyLocalization();

    private void OnSessionKhmerLineHeightChanged(object? sender, EventArgs e) => UpdatePreview();

    private void OnSessionUiTypographyChanged(object? sender, EventArgs e)
    {
        if (_session is null)
        {
            return;
        }

        FontFamily = _session.GetUiFontFamily();
        FontSize = _session.GetUiFontDipSize();
        UpdatePreview();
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

        PageTitleText.Text = loc.Get("explorer_title");
        SubtitleText.Text = loc.Get("explorer_subtitle");
        SearchBox.PlaceholderText = loc.Get("search_fonts");
        KhmerFilterCheckBox.Content = loc.Get("explorer_filter_khmer");
        EmptyStateText.Text = loc.Get("explorer_empty_state");

        SizeBox.Header = loc.Get("font_size");
        WeightCombo.Header = loc.Get("font_weight");
        ItalicSwitch.Header = loc.Get("font_italic");

        if (WeightCombo.Items.Count == 4)
        {
            int idx = WeightCombo.SelectedIndex;
            ((ComboBoxItem)WeightCombo.Items[0]).Content = loc.Get("weight_light");
            ((ComboBoxItem)WeightCombo.Items[1]).Content = loc.Get("weight_regular");
            ((ComboBoxItem)WeightCombo.Items[2]).Content = loc.Get("weight_semibold");
            ((ComboBoxItem)WeightCombo.Items[3]).Content = loc.Get("weight_bold");
            WeightCombo.SelectedIndex = -1;
            WeightCombo.SelectedIndex = idx < 0 ? 1 : idx;
        }

        CustomSampleBox.Header = loc.Get("explorer_custom_sample_header");
        CustomSampleBox.PlaceholderText = loc.Get("explorer_custom_sample_placeholder");
        PreviewEnLabel.Text = loc.Get("preview_en_label");
        PreviewKmLabel.Text = loc.Get("preview_km_label");
        ApplyToAllButton.Content = loc.Get("explorer_apply_all");
        AssignElementButton.Content = loc.Get("explorer_assign_element");
        ApplyNowButton.Content = loc.Get("explorer_apply_now");

        RebuildAssignFlyout();
        UpdateFontsCount();
        UpdatePreview();
    }

    private void RebuildAssignFlyout()
    {
        if (_session is null)
        {
            return;
        }

        AssignElementFlyout.Items.Clear();
        foreach (var element in _session.Elements)
        {
            var menuItem = new MenuFlyoutItem
            {
                Text = element.DisplayName,
                Tag = element.Key,
                Icon = new FontIcon { Glyph = element.IconGlyph }
            };
            menuItem.Click += OnAssignSingleElementClick;
            AssignElementFlyout.Items.Add(menuItem);
        }
    }

    private void ApplyFilter()
    {
        IEnumerable<FontFamilyItem> query = _allFonts;

        if (KhmerFilterCheckBox.IsChecked == true)
        {
            query = query.Where(f => f.IsKhmerOrAgentOs);
        }

        string text = SearchBox.Text?.Trim() ?? string.Empty;
        if (!string.IsNullOrEmpty(text))
        {
            query = query.Where(f => f.Name.Contains(text, StringComparison.OrdinalIgnoreCase));
        }

        List<FontFamilyItem> filtered = query.ToList();
        FontsListView.ItemsSource = filtered;
        EmptyStateText.Visibility = filtered.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        UpdateFontsCount(filtered.Count);

        var match = filtered.FirstOrDefault(f =>
            string.Equals(f.Name, _selectedFamily, StringComparison.OrdinalIgnoreCase))
            ?? filtered.FirstOrDefault();

        if (match is not null)
        {
            FontsListView.SelectedItem = match;
            FontsListView.ScrollIntoView(match);
            _selectedFamily = match.Name;
        }

        UpdatePreview();
    }

    private void UpdateFontsCount(int? count = null)
    {
        if (_session is null)
        {
            return;
        }

        int value = count ?? (FontsListView.ItemsSource as System.Collections.ICollection)?.Count ?? _allFonts.Count;
        FontsCountText.Text = _session.Loc.Format("fonts_count", value);
    }

    private FontSpec BuildCurrentFontSpec()
    {
        int size = double.IsNaN(SizeBox.Value) ? 9 : Math.Clamp((int)Math.Round(SizeBox.Value), 6, 36);
        int weight = (WeightCombo.SelectedItem as ComboBoxItem)?.Tag is int w ? w : 400;
        bool italic = ItalicSwitch.IsOn;
        return new FontSpec(_selectedFamily, size, weight, italic);
    }

    private void UpdatePreview()
    {
        if (_session is null || !_isInitialized)
        {
            return;
        }

        var loc = _session.Loc;
        var spec = BuildCurrentFontSpec();

        SelectedFontTitle.Text = spec.Family;
        SelectedFontSummary.Text = spec.FormatDisplay();

        var fontFamily = spec.ToWinUIFontFamily();
        var fontWeight = spec.ToWinUIFontWeight();
        var fontStyle = spec.ToWinUIFontStyle();
        double previewDipSize = Math.Clamp(spec.PointSize * 96.0 / 72.0, 12, 32);

        string customText = CustomSampleBox.Text?.Trim() ?? string.Empty;
        PreviewEnText.Text = string.IsNullOrEmpty(customText) ? loc.Get("preview_sample_en") : customText;
        PreviewKmText.Text = string.IsNullOrEmpty(customText) ? loc.Get("preview_sample_km") : customText;

        PreviewEnText.FontFamily = fontFamily;
        PreviewEnText.FontWeight = fontWeight;
        PreviewEnText.FontStyle = fontStyle;
        PreviewEnText.FontSize = previewDipSize;
        PreviewEnText.LineHeight = _session.GetUiLineHeight(previewDipSize);

        PreviewKmText.FontFamily = fontFamily;
        PreviewKmText.FontWeight = fontWeight;
        PreviewKmText.FontStyle = fontStyle;
        PreviewKmText.FontSize = previewDipSize;
        PreviewKmText.LineHeight = _session.GetUiLineHeight(previewDipSize);

        var coverage = Win32FontMetricsService.CheckKhmerGlyphCoverage(spec.Family);
        if (coverage.IsComplete)
        {
            GlyphCoverageInfoBar.Severity = InfoBarSeverity.Success;
            GlyphCoverageInfoBar.Title = loc.Get("glyph_ok_title");
            GlyphCoverageInfoBar.Message = loc.Format("glyph_ok_msg", coverage.FontFamily);
        }
        else
        {
            GlyphCoverageInfoBar.Severity = InfoBarSeverity.Informational;
            GlyphCoverageInfoBar.Title = loc.Get("glyph_warn_title");
            GlyphCoverageInfoBar.Message = loc.Format("glyph_warn_msg", coverage.FontFamily);
        }
    }

    private void OnSearchTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (_isInitialized)
        {
            ApplyFilter();
        }
    }

    private void OnKhmerFilterChanged(object sender, RoutedEventArgs e)
    {
        if (_isInitialized)
        {
            ApplyFilter();
        }
    }

    private void OnFontsSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitialized && FontsListView.SelectedItem is FontFamilyItem item)
        {
            _selectedFamily = item.Name;
            UpdatePreview();
        }
    }

    private void OnStyleControlChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_isInitialized)
        {
            UpdatePreview();
        }
    }

    private void OnStyleSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitialized)
        {
            UpdatePreview();
        }
    }

    private void OnItalicToggled(object sender, RoutedEventArgs e)
    {
        if (_isInitialized)
        {
            UpdatePreview();
        }
    }

    private void OnCustomSampleChanged(object sender, TextChangedEventArgs e)
    {
        if (_isInitialized)
        {
            UpdatePreview();
        }
    }

    private void OnApplyToAllClick(object sender, RoutedEventArgs e)
    {
        if (_session is null)
        {
            return;
        }

        var spec = BuildCurrentFontSpec();
        _session.ApplyFontToAll(spec);

        StatusInfoBar.Severity = InfoBarSeverity.Informational;
        StatusInfoBar.Title = _session.Loc.Get("explorer_assigned_title");
        StatusInfoBar.Message = _session.Loc.Format("explorer_assigned_all_msg", spec.FormatDisplay());
        ApplyNowButton.Visibility = Visibility.Visible;
        StatusInfoBar.IsOpen = true;
    }

    private void OnAssignSingleElementClick(object sender, RoutedEventArgs e)
    {
        if (_session is null || sender is not MenuFlyoutItem { Tag: string key, Text: string label })
        {
            return;
        }

        var spec = BuildCurrentFontSpec();
        _session.SetElementFontByKey(key, spec);

        StatusInfoBar.Severity = InfoBarSeverity.Informational;
        StatusInfoBar.Title = _session.Loc.Get("explorer_assigned_title");
        StatusInfoBar.Message = _session.Loc.Format("explorer_assigned_one_msg", spec.FormatDisplay(), label);
        ApplyNowButton.Visibility = Visibility.Visible;
        StatusInfoBar.IsOpen = true;
    }

    private void OnApplyNowClick(object sender, RoutedEventArgs e)
    {
        if (_session is null)
        {
            return;
        }

        bool ok = _session.ApplyToWindows();
        ApplyNowButton.Visibility = Visibility.Collapsed;
        StatusInfoBar.Severity = ok ? InfoBarSeverity.Success : InfoBarSeverity.Error;
        StatusInfoBar.Title = _session.Loc.Get(ok ? "success" : "error");
        StatusInfoBar.Message = _session.Loc.Get(ok ? "success_msg" : "error_msg");
        StatusInfoBar.IsOpen = true;
    }
}
