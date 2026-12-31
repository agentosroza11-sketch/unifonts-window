using System.Collections.Concurrent;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace KhmerWordAddIn.Interop;

/// <summary>
/// Generates and caches crisp Windows 11 / AgentOS Fluent 32x32 and 16x16 alpha-transparent COM IPictureDisp icons
/// using Agentos UI typography and a cohesive Fluent color palette across every button in the Khmer Ribbon tab.
/// Caching keeps every COM IPictureDisp alive for the Word session so GC never invalidates ribbon icons.
/// </summary>
public static class RibbonIconFactory
{
    private static readonly ConcurrentDictionary<string, object> PictureCache = new(StringComparer.Ordinal);
    private static readonly Color LightInkColor = Color.FromArgb(46, 52, 64);
    private static readonly Color DarkInkColor = Color.FromArgb(235, 240, 248);
    private static readonly Color AccentBlue = Color.FromArgb(0, 103, 192);
    private static readonly Color SoftBlueFill = Color.FromArgb(34, 0, 103, 192);
    private static readonly Color AccentGreen = Color.FromArgb(15, 123, 15);
    private static readonly Color AccentAmber = Color.FromArgb(202, 80, 16);

    public static Font CreateAgentOsFont(float sizePt, FontStyle style = FontStyle.Regular, GraphicsUnit unit = GraphicsUnit.Point)
    {
        string[] preferred = ["Agentos UI", "AgentosUI", "Khmer OS System", "Khmer OS Siemreap", "Leelawadee UI", "Segoe UI"];
        foreach (string family in preferred)
        {
            try
            {
                using var ff = new FontFamily(family);
                if (string.Equals(ff.Name, family, StringComparison.OrdinalIgnoreCase))
                {
                    return new Font(family, sizePt, style, unit);
                }
            }
            catch
            {
                // Font not installed; try next fallback
            }
        }
        return new Font(SystemFonts.MessageBoxFont?.FontFamily ?? FontFamily.GenericSansSerif, sizePt, style, unit);
    }

    public static object? CreatePictureDisp(string controlId)
    {
        OfficeThemeMode themeMode = OfficeThemeService.GetCurrentThemeMode();
        string cacheKey = $"{controlId}|{themeMode}";
        if (PictureCache.TryGetValue(cacheKey, out object? cached))
        {
            return cached;
        }

        int size = 32;
        using var bmp = RenderIconBitmap(controlId, size, themeMode == OfficeThemeMode.Dark);
        object? picture = BitmapToPictureDisp(bmp);
        if (picture != null)
        {
            PictureCache[cacheKey] = picture;
        }
        return picture;
    }

    public static Bitmap RenderIconBitmap(string controlId, int size = 32, bool isDarkTheme = false)
    {
        var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.Clear(Color.Transparent);

        Color inkColor = isDarkTheme ? DarkInkColor : LightInkColor;
        float s = size / 32f;
        using var inkPen = new Pen(inkColor, Math.Max(1.2f, 1.8f * s)) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var bluePen = new Pen(AccentBlue, Math.Max(1.3f, 2.0f * s)) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var greenPen = new Pen(AccentGreen, Math.Max(1.5f, 2.3f * s)) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var amberPen = new Pen(AccentAmber, Math.Max(1.3f, 2.0f * s)) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var inkBrush = new SolidBrush(inkColor);
        using var blueBrush = new SolidBrush(AccentBlue);
        using var softBlue = new SolidBrush(SoftBlueFill);

        switch (controlId)
        {
            case "BtnCheckDocument":
                // AgentosUI Khmer "ក" + Green Checkmark inside subtle rounded Fluent card
                FillAndDrawRoundedRect(g, new RectangleF(3 * s, 2 * s, 26 * s, 28 * s), 5 * s, softBlue, inkPen);
                DrawAgentOsGlyph(g, "ក", new RectangleF(3 * s, 1 * s, 18 * s, 18 * s), 13.5f * s, FontStyle.Bold, inkBrush);
                g.DrawLines(greenPen, [new PointF(12 * s, 21 * s), new PointF(16.5f * s, 25.5f * s), new PointF(25.5f * s, 15.5f * s)]);
                break;

            case "BtnToggleReviewPane":
                // Split page + AgentOS blue review sidebar
                FillAndDrawRoundedRect(g, new RectangleF(2.5f * s, 4 * s, 27 * s, 24 * s), 4 * s, null, inkPen);
                g.FillRectangle(softBlue, 18 * s, 5 * s, 10.5f * s, 22 * s);
                g.DrawLine(inkPen, 18 * s, 4 * s, 18 * s, 28 * s);
                g.DrawLine(inkPen, 6 * s, 10 * s, 14.5f * s, 10 * s);
                g.DrawLine(inkPen, 6 * s, 15.5f * s, 14.5f * s, 15.5f * s);
                g.DrawLine(inkPen, 6 * s, 21 * s, 12.5f * s, 21 * s);
                g.DrawLine(bluePen, 21 * s, 10.5f * s, 26 * s, 10.5f * s);
                g.DrawLine(bluePen, 21 * s, 16 * s, 26 * s, 16 * s);
                g.DrawLine(bluePen, 21 * s, 21.5f * s, 26 * s, 21.5f * s);
                break;

            case "BtnToggleAutoSuggest":
                // Two floating suggestion pills above cursor bar
                FillAndDrawRoundedRect(g, new RectangleF(2 * s, 4 * s, 13 * s, 11 * s), 3 * s, softBlue, bluePen);
                FillAndDrawRoundedRect(g, new RectangleF(17 * s, 4 * s, 13 * s, 11 * s), 3 * s, null, inkPen);
                g.DrawLine(inkPen, 4 * s, 24 * s, 22 * s, 24 * s);
                g.DrawLine(bluePen, 24 * s, 18 * s, 24 * s, 29 * s);
                break;

            case "BtnToggleTransliteration":
                // AgentosUI "A→ក"
                DrawAgentOsGlyph(g, "A", new RectangleF(0, 3 * s, 14 * s, 26 * s), 14f * s, FontStyle.Bold, inkBrush);
                g.DrawLine(bluePen, 12 * s, 16 * s, 20 * s, 16 * s);
                DrawAgentOsGlyph(g, "ក", new RectangleF(18 * s, 2 * s, 14 * s, 26 * s), 13.5f * s, FontStyle.Bold, blueBrush);
                break;

            case "BtnClearHighlights":
                // Highlight bar with amber clear cross
                using (var yellowBrush = new SolidBrush(Color.FromArgb(255, 224, 96)))
                {
                    g.FillRectangle(yellowBrush, 3 * s, 19 * s, 20 * s, 8 * s);
                }
                g.DrawRectangle(inkPen, 3 * s, 19 * s, 20 * s, 8 * s);
                g.DrawLine(amberPen, 6 * s, 5 * s, 26 * s, 25 * s);
                g.DrawLine(amberPen, 26 * s, 5 * s, 6 * s, 25 * s);
                break;

            case "BtnFixUnicode":
                // Rounded card + Coeng lightning fix icon
                FillAndDrawRoundedRect(g, new RectangleF(3 * s, 5 * s, 22 * s, 16 * s), 3.5f * s, softBlue, inkPen);
                DrawAgentOsGlyph(g, "្ក", new RectangleF(4 * s, 4 * s, 14 * s, 18 * s), 11.5f * s, FontStyle.Bold, inkBrush);
                g.DrawLines(amberPen, [
                    new PointF(22 * s, 10 * s),
                    new PointF(17.5f * s, 19 * s),
                    new PointF(22.5f * s, 19 * s),
                    new PointF(18.5f * s, 29 * s)
                ]);
                break;

            case "BtnFixWordWrap":
                // Lines + blue wrap arrow
                g.DrawLine(inkPen, 4 * s, 7 * s, 28 * s, 7 * s);
                g.DrawLine(inkPen, 4 * s, 14 * s, 23 * s, 14 * s);
                g.DrawLine(inkPen, 4 * s, 22 * s, 13 * s, 22 * s);
                g.DrawArc(bluePen, 19 * s, 14 * s, 9 * s, 10 * s, 270, 180);
                g.DrawLine(bluePen, 23 * s, 24 * s, 16.5f * s, 24 * s);
                g.DrawLines(bluePen, [new PointF(19.5f * s, 20.5f * s), new PointF(16 * s, 24 * s), new PointF(19.5f * s, 27.5f * s)]);
                break;

            case "BtnConvertLegacy":
                // Legacy → Unicode swap arrows
                DrawAgentOsGlyph(g, "L", new RectangleF(1 * s, 3 * s, 13 * s, 24 * s), 14f * s, FontStyle.Bold, inkBrush);
                g.DrawLine(bluePen, 13 * s, 16 * s, 20 * s, 16 * s);
                DrawAgentOsGlyph(g, "U", new RectangleF(18 * s, 3 * s, 14 * s, 24 * s), 14f * s, FontStyle.Bold, blueBrush);
                break;

            case "BtnToKhmerDigits":
                // AgentosUI "១២"
                DrawAgentOsGlyph(g, "១២", new RectangleF(0, 2 * s, 32 * s, 28 * s), 14f * s, FontStyle.Bold, blueBrush);
                break;

            case "BtnNumberToWords":
                // "12" → text lines
                DrawAgentOsGlyph(g, "12", new RectangleF(0, 3 * s, 18 * s, 26 * s), 12f * s, FontStyle.Bold, blueBrush);
                g.DrawLine(inkPen, 19 * s, 10 * s, 29 * s, 10 * s);
                g.DrawLine(inkPen, 19 * s, 16 * s, 29 * s, 16 * s);
                g.DrawLine(inkPen, 19 * s, 22 * s, 26 * s, 22 * s);
                break;

            case "BtnInsertKhmerDate":
                // Modern Fluent calendar + crescent moon accent
                FillAndDrawRoundedRect(g, new RectangleF(4 * s, 6 * s, 24 * s, 22 * s), 4 * s, null, inkPen);
                g.FillRectangle(softBlue, 5 * s, 7 * s, 22 * s, 6 * s);
                g.DrawLine(inkPen, 4 * s, 13 * s, 28 * s, 13 * s);
                g.DrawLine(inkPen, 10 * s, 3.5f * s, 10 * s, 8 * s);
                g.DrawLine(inkPen, 22 * s, 3.5f * s, 22 * s, 8 * s);
                g.DrawArc(bluePen, 12 * s, 16 * s, 8 * s, 8 * s, 40, 240);
                break;

            case "BtnInsertOfficialHeader":
                // Document page with blue centered letterhead banner
                FillAndDrawRoundedRect(g, new RectangleF(5 * s, 3 * s, 22 * s, 26 * s), 3.5f * s, null, inkPen);
                g.FillRectangle(softBlue, 7 * s, 5 * s, 18 * s, 8.5f * s);
                g.DrawLine(bluePen, 9 * s, 8 * s, 23 * s, 8 * s);
                g.DrawLine(bluePen, 11 * s, 11.5f * s, 21 * s, 11.5f * s);
                g.DrawLine(inkPen, 9 * s, 18 * s, 23 * s, 18 * s);
                g.DrawLine(inkPen, 9 * s, 23 * s, 20 * s, 23 * s);
                break;

            case "BtnToggleDictionaryPane":
                // Open book + Fluent blue magnifier
                FillAndDrawRoundedRect(g, new RectangleF(3 * s, 4 * s, 12.5f * s, 22 * s), 2.5f * s, softBlue, inkPen);
                FillAndDrawRoundedRect(g, new RectangleF(15.5f * s, 4 * s, 12.5f * s, 22 * s), 2.5f * s, null, inkPen);
                g.DrawEllipse(bluePen, 15.5f * s, 13.5f * s, 9.5f * s, 9.5f * s);
                g.DrawLine(bluePen, 23.5f * s, 21.5f * s, 28.5f * s, 27 * s);
                break;

            default:
                FillAndDrawRoundedRect(g, new RectangleF(5 * s, 4 * s, 22 * s, 24 * s), 4 * s, softBlue, inkPen);
                break;
        }

        return bmp;
    }

    private static void DrawAgentOsGlyph(Graphics g, string text, RectangleF rect, float pxSize, FontStyle style, Brush brush)
    {
        using var font = CreateAgentOsFont(Math.Max(7f, pxSize), style, GraphicsUnit.Pixel);
        using var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(text, font, brush, rect, fmt);
    }

    private static void FillAndDrawRoundedRect(Graphics g, RectangleF rect, float radius, Brush? fill, Pen stroke)
    {
        float d = radius * 2;
        using var path = new GraphicsPath();
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        if (fill != null) g.FillPath(fill, path);
        g.DrawPath(stroke, path);
    }

    private static object? BitmapToPictureDisp(Bitmap bitmap)
    {
        IntPtr hIcon = bitmap.GetHicon();
        if (hIcon == IntPtr.Zero) return null;

        var desc = new PictDescIcon
        {
            cbSizeOfStruct = Marshal.SizeOf<PictDescIcon>(),
            picType = 3, // PICTYPE_ICON (full 32-bit alpha transparency)
            hicon = hIcon
        };

        Guid iidDispatch = new("00020400-0000-0000-C000-000000000046");
        int hr = OleCreatePictureIndirect(ref desc, ref iidDispatch, fOwn: true, out object? picture);
        if (hr != 0 || picture == null)
        {
            DestroyIcon(hIcon);
            return null;
        }
        return picture;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PictDescIcon
    {
        public int cbSizeOfStruct;
        public int picType;
        public IntPtr hicon;
    }

    [DllImport("oleaut32.dll", PreserveSig = true)]
    private static extern int OleCreatePictureIndirect(
        ref PictDescIcon pictDesc,
        ref Guid riid,
        [MarshalAs(UnmanagedType.Bool)] bool fOwn,
        [MarshalAs(UnmanagedType.IDispatch)] out object? ppvObj);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
