using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Window11FontChanger.Models;
using Window11FontChanger.Services;

namespace Window11FontChanger.Dialogs;

public sealed class FontPickerDialog : ContentDialog
{
    private readonly List<string> _allFamilies;
    private readonly TextBox _searchBox;
    private readonly ListView _fontList;
    private readonly NumberBox _sizeBox;
    private readonly ComboBox _weightCombo;
    private readonly CheckBox _italicCheck;
    private readonly TextBlock _previewEn;
    private readonly TextBlock _previewKm;
    private readonly TextBlock _selectedSummary;

    private string _selectedFamily;

    public FontSpec SelectedFont { get; private set; }

    public FontPickerDialog(
        string title,
        FontSpec initialFont,
        IReadOnlyList<string> installedFamilies,
        LocalizationService loc,
        XamlRoot xamlRoot,
        ElementTheme theme)
    {
        Title = title;
        PrimaryButtonText = loc.Get("dialog_ok");
        CloseButtonText = loc.Get("dialog_cancel");
        DefaultButton = ContentDialogButton.Primary;
        XamlRoot = xamlRoot;
        RequestedTheme = theme;

        _allFamilies = [.. installedFamilies];
        if (!string.IsNullOrWhiteSpace(initialFont.Family) &&
            !_allFamilies.Contains(initialFont.Family, StringComparer.OrdinalIgnoreCase))
        {
            _allFamilies.Insert(0, initialFont.Family);
        }

        _selectedFamily = initialFont.Family;
        SelectedFont = initialFont;

        _searchBox = new TextBox
        {
            PlaceholderText = loc.Get("search_fonts"),
            Margin = new Thickness(0, 0, 0, 8)
        };
        _searchBox.TextChanged += OnSearchTextChanged;

        _fontList = new ListView
        {
            Height = 200,
            SelectionMode = ListViewSelectionMode.Single,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6)
        };
        _fontList.BorderBrush = (Brush)Application.Current.Resources["ControlStrokeColorDefaultBrush"];
        _fontList.Background = (Brush)Application.Current.Resources["ControlFillColorDefaultBrush"];
        _fontList.SelectionChanged += OnFontListSelectionChanged;

        _sizeBox = new NumberBox
        {
            Header = loc.Get("font_size"),
            Minimum = 6,
            Maximum = 36,
            Value = Math.Clamp(initialFont.PointSize, 6, 36),
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
            SmallChange = 1,
            LargeChange = 2,
            MinWidth = 120
        };
        _sizeBox.ValueChanged += (_, _) => UpdatePreview();

        _weightCombo = new ComboBox
        {
            Header = loc.Get("font_weight"),
            MinWidth = 160,
            Items =
            {
                new ComboBoxItem { Content = loc.Get("weight_light"), Tag = 300 },
                new ComboBoxItem { Content = loc.Get("weight_regular"), Tag = 400 },
                new ComboBoxItem { Content = loc.Get("weight_semibold"), Tag = 600 },
                new ComboBoxItem { Content = loc.Get("weight_bold"), Tag = 700 }
            }
        };
        _weightCombo.SelectedIndex = initialFont.Weight switch
        {
            <= 300 => 0,
            >= 700 => 3,
            >= 600 => 2,
            _ => 1
        };
        _weightCombo.SelectionChanged += (_, _) => UpdatePreview();

        _italicCheck = new CheckBox
        {
            Content = loc.Get("font_italic"),
            IsChecked = initialFont.IsItalic,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(4, 0, 0, 2)
        };
        _italicCheck.Checked += (_, _) => UpdatePreview();
        _italicCheck.Unchecked += (_, _) => UpdatePreview();

        var optionsGrid = new Grid
        {
            ColumnSpacing = 12,
            Margin = new Thickness(0, 12, 0, 12)
        };
        optionsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        optionsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        optionsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(_sizeBox, 0);
        Grid.SetColumn(_weightCombo, 1);
        Grid.SetColumn(_italicCheck, 2);
        optionsGrid.Children.Add(_sizeBox);
        optionsGrid.Children.Add(_weightCombo);
        optionsGrid.Children.Add(_italicCheck);

        _selectedSummary = new TextBlock
        {
            FontSize = 12,
            Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"]
        };

        _previewEn = new TextBlock
        {
            Text = loc.Get("preview_sample_en"),
            TextWrapping = TextWrapping.Wrap
        };

        _previewKm = new TextBlock
        {
            Text = loc.Get("preview_sample_km"),
            TextWrapping = TextWrapping.Wrap
        };

        var previewBorder = new Border
        {
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(12),
            BorderThickness = new Thickness(1),
            BorderBrush = (Brush)Application.Current.Resources["CardStrokeColorDefaultBrush"],
            Background = (Brush)Application.Current.Resources["CardBackgroundFillColorDefaultBrush"],
            Child = new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    new TextBlock
                    {
                        Text = loc.Get("preview"),
                        FontSize = 12,
                        Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"]
                    },
                    _previewEn,
                    _previewKm,
                    _selectedSummary
                }
            }
        };

        var root = new StackPanel
        {
            MinWidth = 440,
            Children =
            {
                new TextBlock
                {
                    Text = loc.Get("font_family"),
                    Margin = new Thickness(0, 0, 0, 6)
                },
                _searchBox,
                _fontList,
                optionsGrid,
                previewBorder
            }
        };

        Content = root;

        PopulateFontList(string.Empty);
        UpdatePreview();
    }

    private void PopulateFontList(string filter)
    {
        _fontList.Items.Clear();

        IEnumerable<string> filtered = string.IsNullOrWhiteSpace(filter)
            ? _allFamilies
            : _allFamilies.Where(f => f.Contains(filter.Trim(), StringComparison.OrdinalIgnoreCase));

        ListViewItem? toSelect = null;
        foreach (string family in filtered)
        {
            var item = new ListViewItem
            {
                Tag = family,
                Content = new TextBlock
                {
                    Text = family,
                    FontFamily = new FontFamily(family),
                    FontSize = 14
                }
            };
            _fontList.Items.Add(item);

            if (string.Equals(family, _selectedFamily, StringComparison.OrdinalIgnoreCase))
            {
                toSelect = item;
            }
        }

        if (toSelect is not null)
        {
            _fontList.SelectedItem = toSelect;
            _fontList.ScrollIntoView(toSelect);
        }
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        PopulateFontList(_searchBox.Text);
    }

    private void OnFontListSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_fontList.SelectedItem is ListViewItem { Tag: string family })
        {
            _selectedFamily = family;
            UpdatePreview();
        }
    }

    private void UpdatePreview()
    {
        int size = double.IsNaN(_sizeBox.Value) ? 9 : Math.Clamp((int)Math.Round(_sizeBox.Value), 6, 36);
        int weight = (_weightCombo.SelectedItem as ComboBoxItem)?.Tag is int w ? w : 400;
        bool isItalic = _italicCheck.IsChecked == true;

        SelectedFont = new FontSpec(_selectedFamily, size, weight, isItalic);

        var fontFamily = SelectedFont.ToWinUIFontFamily();
        var fontWeight = SelectedFont.ToWinUIFontWeight();
        var fontStyle = SelectedFont.ToWinUIFontStyle();
        double previewDipSize = Math.Clamp(size * 96.0 / 72.0, 12, 28);

        _previewEn.FontFamily = fontFamily;
        _previewEn.FontWeight = fontWeight;
        _previewEn.FontStyle = fontStyle;
        _previewEn.FontSize = previewDipSize;

        _previewKm.FontFamily = fontFamily;
        _previewKm.FontWeight = fontWeight;
        _previewKm.FontStyle = fontStyle;
        _previewKm.FontSize = previewDipSize;

        _selectedSummary.Text = SelectedFont.FormatDisplay();
    }
}
