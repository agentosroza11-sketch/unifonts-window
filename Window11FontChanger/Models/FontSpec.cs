using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;

namespace Window11FontChanger.Models;

public sealed record FontSpec(
    string Family,
    int PointSize = 9,
    int Weight = 400,
    bool IsItalic = false)
{
    public static FontSpec WindowsDefault => new("Segoe UI", 9, 400, false);
    public static FontSpec AgentOsPreset => new("AgentosUI", 9, 400, false);

    public string FormatDisplay()
    {
        var parts = new List<string> { Family, $"{PointSize} pt" };

        if (Weight >= 700)
        {
            parts.Add("Bold");
        }
        else if (Weight >= 600)
        {
            parts.Add("SemiBold");
        }
        else if (Weight <= 300)
        {
            parts.Add("Light");
        }

        if (IsItalic)
        {
            parts.Add("Italic");
        }

        return string.Join(", ", parts);
    }

    public FontFamily ToWinUIFontFamily() => new(string.IsNullOrWhiteSpace(Family) ? "Segoe UI" : Family);

    public FontWeight ToWinUIFontWeight() => Weight switch
    {
        <= 300 => FontWeights.Light,
        >= 700 => FontWeights.Bold,
        >= 600 => FontWeights.SemiBold,
        _ => FontWeights.Normal
    };

    public FontStyle ToWinUIFontStyle() => IsItalic ? FontStyle.Italic : FontStyle.Normal;
}
