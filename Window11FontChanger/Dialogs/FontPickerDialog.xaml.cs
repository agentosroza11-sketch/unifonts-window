using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Window11FontChanger.Models;
using Window11FontChanger.Services;

namespace Window11FontChanger.Dialogs;

public sealed partial class FontPickerDialog : ContentDialog
{
    private readonly List<FontFamilyItem> _allFamilies;
    private readonly LocalizationService _loc;
    private readonly double _khmerLineHeight;
    private string _selectedFamily;
    private bool _isInitialized;

    public FontSpec SelectedFont { get; private set; }

    public FontPickerDialog(
        string title,
        FontSpec initialFont,
        IReadOnlyList<FontFamilyItem> installedFamilies,
        LocalizationService loc,
        FontFamily uiFontFamily,
        double uiFontDipSize,
        double khmerLineHeight,
        XamlRoot xamlRoot,
        ElementTheme theme)
    {
        InitializeComponent();

        _loc = loc;
        _khmerLineHeight = Math.Clamp(khmerLineHeight, 1.0, 2.2);
        Title = title;
        PrimaryButtonText = loc.Get("dialog_ok");
        CloseButtonText = loc.Get("dialog_cancel");
        XamlRoot = xamlRoot;
        RequestedTheme = theme;
        FontFamily = uiFontFamily;
        FontSize = uiFontDipSize;

        _allFamilies = [.. installedFamilies];
        if (!string.IsNullOrWhiteSpace(initialFont.Family) &&
            !_allFamilies.Any(f => string.Equals(f.Name, initialFont.Family, StringComparison.OrdinalIgnoreCase)))
        {
            _allFamilies.Insert(0, new FontFamilyItem(initialFont.Family));
        }

        _selectedFamily = initialFont.Family;
        SelectedFont = initialFont;

        FontFamilyLabel.Text = loc.Get("font_family");
        SearchBox.PlaceholderText = loc.Get("search_fonts");
        KhmerFilterCheckBox.Content = loc.Get("filter_khmer");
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

    private void PopulateFontList(string filter)
    {
        IEnumerable<FontFamilyItem> source = KhmerFilterCheckBox.IsChecked == true
            ? _allFamilies.Where(f => f.IsKhmerOrAgentOs)
            : _allFamilies;

        if (!string.IsNullOrWhiteSpace(filter))
        {
            string trimmed = filter.Trim();
            source = source.Where(f => f.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase));
        }

        List<FontFamilyItem> matches = source.ToList();
        FontsCountText.Text = _loc.Format("fonts_count", matches.Count);
        FontListView.ItemsSource = matches;

        FontFamilyItem? toSelect = matches.FirstOrDefault(f =>
            string.Equals(f.Name, _selectedFamily, StringComparison.OrdinalIgnoreCase));

        if (toSelect is not null)
        {
            FontListView.SelectedItem = toSelect;
            FontListView.ScrollIntoView(toSelect);
        }
    }

    private void OnSearchTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (_isInitialized)
        {
            PopulateFontList(sender.Text);
        }
    }

    private void OnKhmerFilterChanged(object sender, RoutedEventArgs e)
    {
        if (_isInitialized)
        {
            PopulateFontList(SearchBox.Text);
        }
    }

    private void OnFontListSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitialized && FontListView.SelectedItem is FontFamilyItem item)
        {
            _selectedFamily = item.Name;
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
