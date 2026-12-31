using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using KhmerWordAddIn.Interop;
using KhmerWordAddIn.Monitoring;

namespace KhmerWordAddIn.UI;

/// <summary>
/// Strictly non-activating, self-painted Fluent horizontal suggestion badge bar positioned above Word's cursor.
/// Paints all badges directly onto a single double-buffered HWND (no child controls!) and displays via
/// Win32 SetWindowPos(SWP_NOACTIVATE | SWP_SHOWWINDOW) + UpdateWindow so:
/// 1) It NEVER renders a blank white box (unlike child controls when Form.Visible is bypassed).
/// 2) Word NEVER loses keyboard focus, even while typing continuously or clicking a badge.
/// </summary>
public sealed class SuggestionBadgePopup : Form
{
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_TOPMOST = 0x00000008;
    private const int WM_MOUSEACTIVATE = 0x0021;
    private const int MA_NOACTIVATE = 3;
    private const int SW_HIDE = 0;

    private static readonly IntPtr HWND_TOPMOST = new(-1);
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_SHOWWINDOW = 0x0040;
    private const uint SWP_NOOWNERZORDER = 0x0200;
    private const int DWMWA_NCRENDERING_POLICY = 2;
    private const int DWMNCRP_DISABLED = 1;
    private const uint RDW_INVALIDATE = 0x0001;
    private const uint RDW_ERASE = 0x0004;
    private const uint RDW_ALLCHILDREN = 0x0080;
    private const uint RDW_UPDATENOW = 0x0100;

    private const int PadX = 8;
    private const int PadY = 6;
    private const int BadgeGap = 6;
    private const int BadgePadX = 12;
    private const int BadgeHeight = 36;

    private readonly Font _agentOsFont;
    private readonly Font _hintFont;
    private ThemePalette _cachedPalette;
    private DateTime _paletteLastCheckedUtc = DateTime.MinValue;

    private readonly List<string> _items = new();
    private readonly List<Rectangle> _badgeRects = new();
    private Rectangle _hintRect = Rectangle.Empty;
    private int _selectedIndex = -1;
    private int _hoveredIndex = -1;
    private bool _isShown;

    public event EventHandler<string>? SuggestionChosen;

    public bool IsPopupVisible => _isShown;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int MaxVisibleBadges { get; set; } = 7;

    public string? SelectedSuggestion =>
        _selectedIndex >= 0 && _selectedIndex < _items.Count
            ? _items[_selectedIndex]
            : null;

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TOPMOST;
            return cp;
        }
    }

    public SuggestionBadgePopup()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        ShowInTaskbar = false;
        TopMost = true;
        TabStop = false;
        DoubleBuffered = true;
        Cursor = Cursors.Hand;

        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw,
            true);
        SetStyle(ControlStyles.Selectable, false);

        _agentOsFont = RibbonIconFactory.CreateAgentOsFont(10.5f);
        _hintFont = RibbonIconFactory.CreateAgentOsFont(8.0f);
        _cachedPalette = OfficeThemeService.GetPalette();
        _paletteLastCheckedUtc = DateTime.UtcNow;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_MOUSEACTIVATE)
        {
            m.Result = (IntPtr)MA_NOACTIVATE;
            return;
        }
        base.WndProc(ref m);
    }

    public void ShowSuggestions(IReadOnlyList<string> suggestions, CaretScreenRect caret)
    {
        if (suggestions == null || suggestions.Count == 0)
        {
            HidePopup();
            return;
        }

        if ((DateTime.UtcNow - _paletteLastCheckedUtc).TotalSeconds > 30)
        {
            _cachedPalette = OfficeThemeService.GetPalette();
            _paletteLastCheckedUtc = DateTime.UtcNow;
        }

        _items.Clear();
        int count = Math.Min(suggestions.Count, MaxVisibleBadges);
        for (int i = 0; i < count; i++)
        {
            _items.Add(suggestions[i]);
        }

        _selectedIndex = _items.Count > 0 ? 0 : -1;
        _hoveredIndex = -1;

        Size popupSize = ComputeLayout();
        Point loc = CaretPositionResolver.ComputePopupLocation(caret, popupSize);

        if (!IsHandleCreated)
        {
            CreateHandle();
            try
            {
                int ncrp = DWMNCRP_DISABLED;
                DwmSetWindowAttribute(Handle, DWMWA_NCRENDERING_POLICY, ref ncrp, sizeof(int));
            }
            catch { }
        }

        // Keep WinForms ClientRectangle/Width/Height synchronized with the native HWND bounds
        // and clip to a clean rounded region with zero drop shadow.
        Bounds = new Rectangle(loc, popupSize);
        using (var regionPath = CreateRoundedRect(new Rectangle(0, 0, popupSize.Width, popupSize.Height), 8))
        {
            Region?.Dispose();
            Region = new Region(regionPath);
        }

        SetWindowPos(
            Handle,
            HWND_TOPMOST,
            loc.X,
            loc.Y,
            popupSize.Width,
            popupSize.Height,
            SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_NOOWNERZORDER);

        _isShown = true;
        RedrawWindow(Handle, IntPtr.Zero, IntPtr.Zero, RDW_INVALIDATE | RDW_ERASE | RDW_UPDATENOW | RDW_ALLCHILDREN);
    }

    public void HidePopup()
    {
        if (_isShown && IsHandleCreated)
        {
            ShowWindow(Handle, SW_HIDE);
        }
        _isShown = false;
        _items.Clear();
        _badgeRects.Clear();
        _selectedIndex = -1;
        _hoveredIndex = -1;
    }

    public void SelectNext()
    {
        if (_items.Count == 0) return;
        _selectedIndex = (_selectedIndex + 1) % _items.Count;
        RepaintNow();
    }

    public void SelectPrevious()
    {
        if (_items.Count == 0) return;
        _selectedIndex = (_selectedIndex - 1 + _items.Count) % _items.Count;
        RepaintNow();
    }

    public bool TryPickByIndex(int oneBasedIndex)
    {
        int idx = oneBasedIndex - 1;
        if (idx < 0 || idx >= _items.Count) return false;
        SuggestionChosen?.Invoke(this, _items[idx]);
        return true;
    }

    public bool CommitSelected()
    {
        string? word = SelectedSuggestion;
        if (string.IsNullOrEmpty(word)) return false;
        SuggestionChosen?.Invoke(this, word);
        return true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int hit = HitTest(e.Location);
        if (hit != _hoveredIndex)
        {
            _hoveredIndex = hit;
            RepaintNow();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoveredIndex != -1)
        {
            _hoveredIndex = -1;
            RepaintNow();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        int hit = HitTest(e.Location);
        if (hit >= 0 && hit < _items.Count)
        {
            SuggestionChosen?.Invoke(this, _items[hit]);
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Fully painted in OnPaint with double-buffering to prevent blank white flashes.
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        // Background + smooth outer Fluent rounded border
        using (var bgBrush = new SolidBrush(_cachedPalette.Surface))
        using (var borderPen = new Pen(_cachedPalette.Border, 1f))
        using (var outerPath = CreateRoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), 8))
        {
            g.FillRectangle(bgBrush, ClientRectangle);
            g.DrawPath(borderPen, outerPath);
        }

        // Paint each Khmer suggestion pill badge directly
        for (int i = 0; i < _items.Count && i < _badgeRects.Count; i++)
        {
            Rectangle rect = _badgeRects[i];
            bool isSelected = i == _selectedIndex;
            bool isHovered = i == _hoveredIndex;

            Color bg = isSelected ? _cachedPalette.BadgeSelected
                     : isHovered ? _cachedPalette.BadgeHover
                     : _cachedPalette.BadgeNormal;
            Color fg = isSelected ? _cachedPalette.BadgeSelectedText : _cachedPalette.Text;
            Color border = isSelected ? _cachedPalette.BadgeSelected : _cachedPalette.Border;

            using var path = CreateRoundedRect(rect, 7);
            using var fillBrush = new SolidBrush(bg);
            using var pen = new Pen(border, 1f);
            g.FillPath(fillBrush, path);
            g.DrawPath(pen, path);

            string label = $"{i + 1}  {_items[i]}";
            TextRenderer.DrawText(
                g,
                label,
                _agentOsFont,
                rect,
                fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        if (!_hintRect.IsEmpty)
        {
            TextRenderer.DrawText(
                g,
                "Tab",
                _hintFont,
                _hintRect,
                _cachedPalette.SubText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _agentOsFont.Dispose();
            _hintFont.Dispose();
        }
        base.Dispose(disposing);
    }

    private Size ComputeLayout()
    {
        _badgeRects.Clear();
        int x = PadX;
        int y = PadY;

        for (int i = 0; i < _items.Count; i++)
        {
            string label = $"{i + 1}  {_items[i]}";
            Size textSize = TextRenderer.MeasureText(
                label,
                _agentOsFont,
                new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            int w = Math.Max(56, textSize.Width + BadgePadX * 2);
            _badgeRects.Add(new Rectangle(x, y, w, BadgeHeight));
            x += w + BadgeGap;
        }

        Size hintSize = TextRenderer.MeasureText("Tab", _hintFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
        _hintRect = new Rectangle(x, y, hintSize.Width + 8, BadgeHeight);
        x += _hintRect.Width + PadX;

        int totalHeight = BadgeHeight + PadY * 2;
        return new Size(x, totalHeight);
    }

    private int HitTest(Point pt)
    {
        for (int i = 0; i < _badgeRects.Count; i++)
        {
            if (_badgeRects[i].Contains(pt)) return i;
        }
        return -1;
    }

    private void RepaintNow()
    {
        if (_isShown && IsHandleCreated)
        {
            RedrawWindow(Handle, IntPtr.Zero, IntPtr.Zero, RDW_INVALIDATE | RDW_UPDATENOW | RDW_ALLCHILDREN);
        }
    }

    private static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int x,
        int y,
        int cx,
        int cy,
        uint uFlags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
}
