using Microsoft.UI.Xaml.Media;

namespace Window11FontChanger.Models;

public sealed class FontFamilyItem
{
    private FontFamily? _previewFontFamily;

    public FontFamilyItem(string name)
    {
        Name = name;
        IsKhmerOrAgentOs =
            name.Contains("Khmer", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Agent", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("AgKhmer", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("DaunPenh", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("MoolBoran", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Leelawadee", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Noto Sans Khmer", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Kantumruy", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Battambang", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Hanuman", StringComparison.OrdinalIgnoreCase);
    }

    public string Name { get; }

    public bool IsKhmerOrAgentOs { get; }

    public FontFamily PreviewFontFamily =>
        _previewFontFamily ??= new FontFamily(string.IsNullOrWhiteSpace(Name) ? "Segoe UI" : Name);
}
