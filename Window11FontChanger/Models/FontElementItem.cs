using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;

namespace Window11FontChanger.Models;

public sealed class FontElementItem : INotifyPropertyChanged
{
    private FontSpec _font;
    private string _displayName;

    public FontElementItem(string key, string displayName, FontSpec font)
    {
        Key = key;
        _displayName = displayName;
        _font = font;
    }

    public string Key { get; }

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

    public FontSpec Font
    {
        get => _font;
        set
        {
            if (_font != value)
            {
                _font = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FontSummary));
                OnPropertyChanged(nameof(PreviewFontFamily));
                OnPropertyChanged(nameof(PreviewFontWeight));
                OnPropertyChanged(nameof(PreviewFontStyle));
            }
        }
    }

    public string FontSummary => _font.FormatDisplay();
    public FontFamily PreviewFontFamily => _font.ToWinUIFontFamily();
    public FontWeight PreviewFontWeight => _font.ToWinUIFontWeight();
    public FontStyle PreviewFontStyle => _font.ToWinUIFontStyle();

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
