using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Window11FontChanger.Models;
using Window11FontChanger.Services;

namespace Window11FontChanger.Dialogs;

public sealed partial class FontPickerDialog : ContentDialog
{
    private readonly List<string> _allFamilies;
    private readonly LocalizationService _loc;
    private readonly double _khmerLineHeight;
    private string _selectedFamily;
    private bool _khmerOnlyFilter;
    private bool _isInitialized;

    public FontSpec SelectedFont { get; private set; }

    public FontPickerDialog(
        string title,
        FontSpec initialFont,
        IReadOnlyList<string> installedFamilies,
        LocalizationService loc,
        double khmerLineHeight,
        XamlRoot xamlRoot,
        ElementTheme theme)
    {
        InitializeComponent();

        _loc = loc;
        _khmerLineHeight = Math.Clamp(khmerLineHeight, 1.2, 2.0);
        DialogTitleText.Text = title;
        PrimaryButtonText = loc.Get("dialog_ok");
        CloseButtonText = loc.Get("dialog_cancel");
        AutomationProperties.SetName(ModalCloseButton, loc.Get("a11y_close_modal"));
        XamlRoot = xamlRoot;
        RequestedTheme = theme;

        FontFamily = loc.CurrentLanguage == AppLanguage.Khmer
            ? new FontFamily("AgentosUI, Leelawadee UI, Segoe UI Variable, Segoe UI")
            : new FontFamily("Segoe UI Variable, Segoe UI");

        _allFamilies = [.. installedFamilies];
        if (!string.IsNullOrWhiteSpace(initialFont.Family) &&
            !_allFamilies.Contains(initialFont.Family, StringComparer.OrdinalIgnoreCase))
        {
            _allFamilies.Insert(0, initialFont.Family);
        }

        _selectedFamily = initialFont.Family;
        SelectedFont = initialFont;

        FontFamilyLabel.Text = loc.Get("font_family");
        SearchBox.PlaceholderText = loc.Get("search_fonts");
        FilterAllToggle.Content = loc.Get("filter_all");
        FilterKhmerToggle.Content = loc.Get("filter_khmer");
        SizeBox.Header = loc.Get("font_size");
        WeightCombo.Header = loc.Get("font_weight");
        ItalicSwitch.Header = loc.Get("font_italic");
        PreviewLabel.Text = loc.Get("preview");
        PreviewEnText.Text = loc.Get("preview_sample_en");
        PreviewKmText.Text = loc.Get("preview_sample_km");

        SizeBox.Value = Math.Clamp(initialFont.PointSize, 6, 36);

        WeightCombo.Items.Add(new ComboBoxItem { Content = loc.Get("weight_light"), Tag = 300 });
        WeightCombo.Items.Add(new ComboBoxItem { Content = loc.Get("weight_regular"), Tag = 400 });
        WeightCombo.Items.Add(new ComboBoxItem { Content = loc.Get("weight_semibold"), Tag = 600 });
        WeightCombo.Items.Add(new ComboBoxItem { Content = loc.Get("weight_bold"), Tag = 700 });
        WeightCombo.SelectedIndex = initialFont.Weight switch
        {
            <= 300 => 0,
            >= 700 => 3,
            >= 600 => 2,
            _ => 1
        };

        ItalicSwitch.IsOn = initialFont.IsItalic;

        _isInitialized = true;
        PopulateFontList(string.Empty);
        UpdatePreview();
    }

    private static bool IsKhmerOrAgentOsFont(string family) =>
        family.Contains("Khmer", StringComparison.OrdinalIgnoreCase) ||
        family.Contains("Agent", StringComparison.OrdinalIgnoreCase) ||
        family.Contains("AgKhmer", StringComparison.OrdinalIgnoreCase) ||
        family.Contains("DaunPenh", StringComparison.OrdinalIgnoreCase) ||
        family.Contains("MoolBoran", StringComparison.OrdinalIgnoreCase) ||
        family.Contains("Leelawadee", StringComparison.OrdinalIgnoreCase) ||
        family.Contains("Noto Sans Khmer", StringComparison.OrdinalIgnoreCase) ||
        family.Contains("Kantumruy", StringComparison.OrdinalIgnoreCase) ||
        family.Contains("Battambang", StringComparison.OrdinalIgnoreCase) ||
        family.Contains("Hanuman", StringComparison.OrdinalIgnoreCase);

    private void PopulateFontList(string filter)
    {
        FontListView.Items.Clear();

        IEnumerable<string> source = _khmerOnlyFilter
            ? _allFamilies.Where(IsKhmerOrAgentOsFont)
            : _allFamilies;

        if (!string.IsNullOrWhiteSpace(filter))
        {
            string trimmed = filter.Trim();
            source = source.Where(f => f.Contains(trimmed, StringComparison.OrdinalIgnoreCase));
        }

        List<string> matches = source.ToList();
        FontsCountText.Text = _loc.Format("fonts_count", matches.Count);

        ListViewItem? toSelect = null;
        foreach (string family in matches)
        {
            var rowGrid = new Grid { ColumnSpacing = 12 };
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var nameText = new TextBlock
            {
                Text = family,
                FontFamily = new FontFamily(family),
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            var sampleText = new TextBlock
            {
                Text = "Aa កខ",
                FontFamily = new FontFamily(family),
                FontSize = 13,
                Opacity = 0.65,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(sampleText, 1);

            rowGrid.Children.Add(nameText);
            rowGrid.Children.Add(sampleText);

            var item = new ListViewItem
            {
                Tag = family,
                Content = rowGrid
            };
            FontListView.Items.Add(item);

            if (string.Equals(family, _selectedFamily, StringComparison.OrdinalIgnoreCase))
            {
                toSelect = item;
            }
        }

        if (toSelect is not null)
        {
            FontListView.SelectedItem = toSelect;
            FontListView.ScrollIntoView(toSelect);
        }
    }

    private void OnSearchTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (!_isInitialized)
        {
            return;
        }

        PopulateFontList(sender.Text);
    }

    private void OnFilterAllClick(object sender, RoutedEventArgs e)
    {
        _khmerOnlyFilter = false;
        FilterAllToggle.IsChecked = true;
        FilterKhmerToggle.IsChecked = false;
        PopulateFontList(SearchBox.Text);
    }

    private void OnFilterKhmerClick(object sender, RoutedEventArgs e)
    {
        _khmerOnlyFilter = true;
        FilterAllToggle.IsChecked = false;
        FilterKhmerToggle.IsChecked = true;
        PopulateFontList(SearchBox.Text);
    }

    private void OnFontListSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitialized && FontListView.SelectedItem is ListViewItem { Tag: string family })
        {
            _selectedFamily = family;
            UpdatePreview();
        }
    }

    private void OnSizeValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_isInitialized)
        {
            UpdatePreview();
        }
    }

    private void OnWeightSelectionChanged(object sender, SelectionChangedEventArgs e)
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

    private void OnModalCloseClick(object sender, RoutedEventArgs e)
    {
        Hide();
    }

    private void UpdatePreview()
    {
        int size = double.IsNaN(SizeBox.Value) ? 9 : Math.Clamp((int)Math.Round(SizeBox.Value), 6, 36);
        int weight = (WeightCombo.SelectedItem as ComboBoxItem)?.Tag is int w ? w : 400;
        bool isItalic = ItalicSwitch.IsOn;

        SelectedFont = new FontSpec(_selectedFamily, size, weight, isItalic);

        var fontFamily = SelectedFont.ToWinUIFontFamily();
        var fontWeight = SelectedFont.ToWinUIFontWeight();
        var fontStyle = SelectedFont.ToWinUIFontStyle();
        double previewDipSize = Math.Clamp(size * 96.0 / 72.0, 12, 26);

        PreviewEnText.FontFamily = fontFamily;
        PreviewEnText.FontWeight = fontWeight;
        PreviewEnText.FontStyle = fontStyle;
        PreviewEnText.FontSize = previewDipSize;

        PreviewKmText.FontFamily = fontFamily;
        PreviewKmText.FontWeight = fontWeight;
        PreviewKmText.FontStyle = fontStyle;
        PreviewKmText.FontSize = previewDipSize;
        PreviewKmText.LineHeight = Math.Round(previewDipSize * _khmerLineHeight, 1);

        SelectedSummaryText.Text = SelectedFont.FormatDisplay();
    }
}
