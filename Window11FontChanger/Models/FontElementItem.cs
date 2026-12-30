using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;

namespace Window11FontChanger.Models;

public sealed class FontElementItem : INotifyPropertyChanged
{
    private FontSpec _font;
    private FontSpec _appliedFont;
    private string _displayName;
    private string _description;
    private string _editTooltip;

    public FontElementItem(string key, string displayName, string description, string iconGlyph, FontSpec font, string editTooltip = "Change font")
    {
        Key = key;
        _displayName = displayName;
        _description = description;
        _editTooltip = editTooltip;
        IconGlyph = iconGlyph;
        _font = font;
        _appliedFont = font;
    }

    public string Key { get; }

    public string IconGlyph { get; }

    public string DisplayName
    {
        get => _displayName;
        set
        {
            if (_displayName != value)
            {
                _displayName = value;
                OnPropertyChanged();
            }
        }
    }

    public string Description
    {
        get => _description;
        set
        {
            if (_description != value)
            {
                _description = value;
                OnPropertyChanged();
            }
        }
    }

    public string EditTooltip
    {
        get => _editTooltip;
        set
        {
            if (_editTooltip != value)
            {
                _editTooltip = value;
                OnPropertyChanged();
            }
        }
    }

    public FontSpec Font
    {
        get => _font;
        set
        {
            if (_font != value)
            {
                _font = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FontFamilyName));
                OnPropertyChanged(nameof(FontSummary));
                OnPropertyChanged(nameof(FontMetaSummary));
                OnPropertyChanged(nameof(PreviewFontFamily));
                OnPropertyChanged(nameof(PreviewFontWeight));
                OnPropertyChanged(nameof(PreviewFontStyle));
                OnPropertyChanged(nameof(IsModified));
                OnPropertyChanged(nameof(ModifiedBadgeVisibility));
            }
        }
    }

    public bool IsModified => _font != _appliedFont;

    public Visibility ModifiedBadgeVisibility => IsModified ? Visibility.Visible : Visibility.Collapsed;

    public string FontFamilyName => _font.Family;

    public string FontSummary => _font.FormatDisplay();

    public string FontMetaSummary
    {
        get
        {
            var parts = new List<string> { $"{_font.PointSize} pt" };

            if (_font.Weight >= 700)
            {
                parts.Add("Bold");
            }
            else if (_font.Weight >= 600)
            {
                parts.Add("SemiBold");
            }
            else if (_font.Weight <= 300)
            {
                parts.Add("Light");
            }
            else
            {
                parts.Add("Regular");
            }

            if (_font.IsItalic)
            {
                parts.Add("Italic");
            }

            return string.Join(" · ", parts);
        }
    }

    public FontFamily PreviewFontFamily => _font.ToWinUIFontFamily();
    public FontWeight PreviewFontWeight => _font.ToWinUIFontWeight();
    public FontStyle PreviewFontStyle => _font.ToWinUIFontStyle();

    public void MarkAsApplied()
    {
        if (_appliedFont != _font)
        {
            _appliedFont = _font;
            OnPropertyChanged(nameof(IsModified));
            OnPropertyChanged(nameof(ModifiedBadgeVisibility));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
