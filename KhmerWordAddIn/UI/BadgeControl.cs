using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using KhmerWordAddIn.Interop;

namespace KhmerWordAddIn.UI;

/// <summary>
/// Reusable pooled Fluent Khmer suggestion badge rendered with Agentos UI.
/// Overrides WM_MOUSEACTIVATE -> MA_NOACTIVATE so even clicking a badge never steals keyboard focus from Word.
/// </summary>
public sealed class BadgeControl : Control
{
    private const int WM_MOUSEACTIVATE = 0x0021;
    private const int MA_NOACTIVATE = 3;

    private bool _selected;
    private bool _hovered;
    private string _suggestionText = string.Empty;
    private int _shortcutIndex;
    private ThemePalette _palette;

    public string SuggestionText => _suggestionText;
    public int ShortcutIndex => _shortcutIndex;

    public event EventHandler<string>? BadgeClicked;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value) return;
            _selected = value;
            Invalidate();
        }
    }

    public BadgeControl(Font agentOsFont, ThemePalette palette)
    {
        _palette = palette;

        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw,
            true);
        SetStyle(ControlStyles.Selectable, false);

        TabStop = false;
        Font = agentOsFont;
        Cursor = Cursors.Hand;
        Margin = new Padding(3, 2, 3, 2);
        AccessibleRole = AccessibleRole.PushButton;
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

    public void UpdateContent(string text, int shortcutIndex, ThemePalette palette)
    {
        bool changed = _suggestionText != text || _shortcutIndex != shortcutIndex || _palette != palette;
        _suggestionText = text;
        _shortcutIndex = shortcutIndex;
        _palette = palette;
        _hovered = false;
        AccessibleName = text;

        if (changed)
        {
            Size textSize = TextRenderer.MeasureText(
                $"{shortcutIndex}  {text}",
                Font,
                new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding);

            // Generous vertical padding so stacked Khmer Coeng subscripts & upper vowels in AgentosUI never clip
            Size = new Size(Math.Max(58, textSize.Width + 24), Math.Max(36, textSize.Height + 16));
            Invalidate();
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && !string.IsNullOrEmpty(_suggestionText))
        {
            BadgeClicked?.Invoke(this, _suggestionText);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        Color bg = _selected ? _palette.BadgeSelected
                 : _hovered ? _palette.BadgeHover
                 : _palette.BadgeNormal;
        Color fg = _selected ? _palette.BadgeSelectedText : _palette.Text;
        Color border = _selected ? _palette.BadgeSelected : _palette.Border;

        using var path = CreateRoundedRect(rect, 7);
        using var fillBrush = new SolidBrush(bg);
        using var borderPen = new Pen(border, 1f);

        g.FillPath(fillBrush, path);
        g.DrawPath(borderPen, path);

        string label = _shortcutIndex is >= 1 and <= 7
            ? $"{_shortcutIndex}  {_suggestionText}"
            : _suggestionText;

        TextRenderer.DrawText(
            g,
            label,
            Font,
            rect,
            fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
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
}
