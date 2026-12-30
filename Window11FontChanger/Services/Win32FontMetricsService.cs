using System.Runtime.InteropServices;
using Window11FontChanger.Models;

namespace Window11FontChanger.Services;

public static class Win32FontMetricsService
{
    public const string ElementIcon = "Font Icon";
    public const string ElementMessageBoxes = "Font Message boxes";
    public const string ElementTooltips = "Font Tooltips";
    public const string ElementMenus = "Font Menus";
    public const string ElementTitleBars = "Font Title Bars";
    public const string ElementPaletteTitles = "Font Palette Titles";

    public static readonly IReadOnlyList<string> ElementKeys = (string[])
    [
        ElementIcon,
        ElementMessageBoxes,
        ElementTooltips,
        ElementMenus,
        ElementTitleBars,
        ElementPaletteTitles
    ];

    private const uint SPI_GETICONTITLELOGFONT = 0x001F;
    private const uint SPI_SETICONTITLELOGFONT = 0x0022;
    private const uint SPI_GETNONCLIENTMETRICS = 0x0029;
    private const uint SPI_SETNONCLIENTMETRICS = 0x002A;

    private const uint SPIF_UPDATEINIFILE = 0x0001;
    private const uint SPIF_SENDCHANGE = 0x0002;

    private const int LOGPIXELSY = 90;
    private const byte DEFAULT_CHARSET = 1;
    private const byte CLEARTYPE_QUALITY = 5;
    private const uint GGI_MARK_NONEXISTING_GLYPHS = 0x0001;

    public sealed record KhmerGlyphCoverageResult(
        string FontFamily,
        bool HasKa,
        bool HasCoeng,
        bool HasAe,
        bool HasZero)
    {
        public bool IsComplete => HasKa && HasCoeng && HasAe && HasZero;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct LOGFONTW
    {
        public int lfHeight;
        public int lfWidth;
        public int lfEscapement;
        public int lfOrientation;
        public int lfWeight;
        public byte lfItalic;
        public byte lfUnderline;
        public byte lfStrikeOut;
        public byte lfCharSet;
        public byte lfOutPrecision;
        public byte lfClipPrecision;
        public byte lfQuality;
        public byte lfPitchAndFamily;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string lfFaceName;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NONCLIENTMETRICSW
    {
        public uint cbSize;
        public int iBorderWidth;
        public int iScrollWidth;
        public int iScrollHeight;
        public int iCaptionWidth;
        public int iCaptionHeight;
        public LOGFONTW lfCaptionFont;
        public int iSmCaptionWidth;
        public int iSmCaptionHeight;
        public LOGFONTW lfSmCaptionFont;
        public int iMenuWidth;
        public int iMenuHeight;
        public LOGFONTW lfMenuFont;
        public LOGFONTW lfStatusFont;
        public LOGFONTW lfMessageFont;
        public int iPaddedBorderWidth;
    }

    private delegate int EnumFontFamExProc(
        ref LOGFONTW lpelfe,
        IntPtr lpntme,
        uint fontType,
        IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SystemParametersInfoW(
        uint uiAction,
        uint uiParam,
        ref NONCLIENTMETRICSW pvParam,
        uint fWinIni);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SystemParametersInfoW(
        uint uiAction,
        uint uiParam,
        ref LOGFONTW pvParam,
        uint fWinIni);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("gdi32.dll")]
    private static extern int GetDeviceCaps(IntPtr hdc, int index);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern int EnumFontFamiliesExW(
        IntPtr hdc,
        ref LOGFONTW lpLogfont,
        EnumFontFamExProc lpProc,
        IntPtr lParam,
        uint dwFlags);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateFontIndirectW(ref LOGFONTW lplf);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern uint GetGlyphIndicesW(
        IntPtr hdc,
        string lpstr,
        int c,
        [Out] ushort[] pgi,
        uint fl);

    public static KhmerGlyphCoverageResult CheckKhmerGlyphCoverage(string fontFamily)
    {
        string face = string.IsNullOrWhiteSpace(fontFamily) ? "Segoe UI" : fontFamily.Trim();
        IntPtr hdc = GetDC(IntPtr.Zero);
        if (hdc == IntPtr.Zero)
        {
            return new KhmerGlyphCoverageResult(face, false, false, false, false);
        }

        IntPtr hFont = IntPtr.Zero;
        IntPtr oldObj = IntPtr.Zero;
        try
        {
            var lf = new LOGFONTW
            {
                lfHeight = -24,
                lfWeight = 400,
                lfCharSet = DEFAULT_CHARSET,
                lfQuality = CLEARTYPE_QUALITY,
                lfFaceName = face.Length > 31 ? face[..31] : face
            };

            hFont = CreateFontIndirectW(ref lf);
            if (hFont == IntPtr.Zero)
            {
                return new KhmerGlyphCoverageResult(face, false, false, false, false);
            }

            oldObj = SelectObject(hdc, hFont);
            const string probes = "\u1780\u17D2\u17C2\u17E0"; // ក ្ ែ ០
            ushort[] indices = new ushort[probes.Length];
            uint result = GetGlyphIndicesW(hdc, probes, probes.Length, indices, GGI_MARK_NONEXISTING_GLYPHS);
            if (result == 0xFFFFFFFF)
            {
                return new KhmerGlyphCoverageResult(face, false, false, false, false);
            }

            return new KhmerGlyphCoverageResult(
                face,
                HasKa: indices[0] != 0xFFFF,
                HasCoeng: indices[1] != 0xFFFF,
                HasAe: indices[2] != 0xFFFF,
                HasZero: indices[3] != 0xFFFF);
        }
        finally
        {
            if (oldObj != IntPtr.Zero)
            {
                SelectObject(hdc, oldObj);
            }
            if (hFont != IntPtr.Zero)
            {
                DeleteObject(hFont);
            }
            ReleaseDC(IntPtr.Zero, hdc);
        }
    }

    public static int GetScreenDpi()
    {
        IntPtr hdc = GetDC(IntPtr.Zero);
        if (hdc == IntPtr.Zero)
        {
            return 96;
        }

        try
        {
            int dpi = GetDeviceCaps(hdc, LOGPIXELSY);
            return dpi > 0 ? dpi : 96;
        }
        finally
        {
            ReleaseDC(IntPtr.Zero, hdc);
        }
    }

    public static Dictionary<string, FontSpec> LoadCurrentFonts()
    {
        int dpi = GetScreenDpi();
        var result = new Dictionary<string, FontSpec>(StringComparer.Ordinal);

        if (TryGetIconTitleLogFont(out var iconLf))
        {
            result[ElementIcon] = LogFontToSpec(iconLf, dpi);
        }
        else
        {
            result[ElementIcon] = FontSpec.WindowsDefault;
        }

        if (TryGetNonClientMetrics(out var ncm))
        {
            result[ElementMessageBoxes] = LogFontToSpec(ncm.lfMessageFont, dpi);
            result[ElementTooltips] = LogFontToSpec(ncm.lfStatusFont, dpi);
            result[ElementMenus] = LogFontToSpec(ncm.lfMenuFont, dpi);
            result[ElementTitleBars] = LogFontToSpec(ncm.lfCaptionFont, dpi);
            result[ElementPaletteTitles] = LogFontToSpec(ncm.lfSmCaptionFont, dpi);
        }
        else
        {
            foreach (string key in ElementKeys)
            {
                result.TryAdd(key, FontSpec.WindowsDefault);
            }
        }

        return result;
    }

    public static bool ApplyAllFonts(IReadOnlyDictionary<string, FontSpec> fontMap)
    {
        int dpi = GetScreenDpi();
        bool allSucceeded = true;

        if (TryGetNonClientMetrics(out var ncm))
        {
            if (fontMap.TryGetValue(ElementMessageBoxes, out var msgFont))
                ncm.lfMessageFont = SpecToLogFont(msgFont, dpi);
            if (fontMap.TryGetValue(ElementTooltips, out var statusFont))
                ncm.lfStatusFont = SpecToLogFont(statusFont, dpi);
            if (fontMap.TryGetValue(ElementMenus, out var menuFont))
                ncm.lfMenuFont = SpecToLogFont(menuFont, dpi);
            if (fontMap.TryGetValue(ElementTitleBars, out var captionFont))
                ncm.lfCaptionFont = SpecToLogFont(captionFont, dpi);
            if (fontMap.TryGetValue(ElementPaletteTitles, out var smCaptionFont))
                ncm.lfSmCaptionFont = SpecToLogFont(smCaptionFont, dpi);

            uint size = (uint)Marshal.SizeOf<NONCLIENTMETRICSW>();
            ncm.cbSize = size;
            if (!SystemParametersInfoW(SPI_SETNONCLIENTMETRICS, size, ref ncm, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE))
            {
                allSucceeded = false;
            }
        }
        else
        {
            allSucceeded = false;
        }

        if (fontMap.TryGetValue(ElementIcon, out var iconFont))
        {
            var iconLf = SpecToLogFont(iconFont, dpi);
            uint lfSize = (uint)Marshal.SizeOf<LOGFONTW>();
            if (!SystemParametersInfoW(SPI_SETICONTITLELOGFONT, lfSize, ref iconLf, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE))
            {
                allSucceeded = false;
            }
        }

        return allSucceeded;
    }

    public static List<string> GetInstalledFontFamilies()
    {
        var families = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        IntPtr hdc = GetDC(IntPtr.Zero);
        if (hdc == IntPtr.Zero)
        {
            return ["Segoe UI", "AgentosUI", "Leelawadee UI", "Khmer OS", "Khmer UI"];
        }

        try
        {
            var lf = new LOGFONTW
            {
                lfCharSet = DEFAULT_CHARSET,
                lfFaceName = string.Empty
            };

            EnumFontFamExProc callback = (ref LOGFONTW lpelfe, IntPtr _, uint _, IntPtr _) =>
            {
                string face = lpelfe.lfFaceName?.Trim() ?? string.Empty;
                if (!string.IsNullOrEmpty(face) && !face.StartsWith('@'))
                {
                    families.Add(face);
                }
                return 1;
            };

            EnumFontFamiliesExW(hdc, ref lf, callback, IntPtr.Zero, 0);
            GC.KeepAlive(callback);
        }
        finally
        {
            ReleaseDC(IntPtr.Zero, hdc);
        }

        var sorted = families.OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
        return sorted.Count > 0 ? sorted : ["Segoe UI", "AgentosUI", "Leelawadee UI"];
    }

    private static bool TryGetNonClientMetrics(out NONCLIENTMETRICSW ncm)
    {
        ncm = new NONCLIENTMETRICSW
        {
            cbSize = (uint)Marshal.SizeOf<NONCLIENTMETRICSW>()
        };
        return SystemParametersInfoW(SPI_GETNONCLIENTMETRICS, ncm.cbSize, ref ncm, 0);
    }

    private static bool TryGetIconTitleLogFont(out LOGFONTW lf)
    {
        lf = new LOGFONTW();
        uint size = (uint)Marshal.SizeOf<LOGFONTW>();
        return SystemParametersInfoW(SPI_GETICONTITLELOGFONT, size, ref lf, 0);
    }

    private static FontSpec LogFontToSpec(LOGFONTW lf, int dpi)
    {
        string family = string.IsNullOrWhiteSpace(lf.lfFaceName) ? "Segoe UI" : lf.lfFaceName.Trim();
        int pointSize = lf.lfHeight == 0
            ? 9
            : Math.Max(6, (int)Math.Round(Math.Abs(lf.lfHeight) * 72.0 / dpi));
        int weight = lf.lfWeight > 0 ? lf.lfWeight : 400;
        bool isItalic = lf.lfItalic != 0;
        return new FontSpec(family, pointSize, weight, isItalic);
    }

    private static LOGFONTW SpecToLogFont(FontSpec spec, int dpi)
    {
        int height = -(int)Math.Round(spec.PointSize * dpi / 72.0);
        string face = spec.Family.Length > 31 ? spec.Family[..31] : spec.Family;
        return new LOGFONTW
        {
            lfHeight = height,
            lfWeight = spec.Weight,
            lfItalic = (byte)(spec.IsItalic ? 1 : 0),
            lfCharSet = DEFAULT_CHARSET,
            lfQuality = CLEARTYPE_QUALITY,
            lfFaceName = face
        };
    }
}
