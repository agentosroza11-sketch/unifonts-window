using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using KhmerWordAddIn.Interop;

namespace KhmerWordAddIn.UI;

internal static class FluentGraphics
{
    public static GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
    {
        float r = Math.Max(1f, Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2f));
        float d = r * 2f;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static Color Blend(Color c1, Color c2, float amount)
    {
        int r = (int)Math.Clamp(c1.R + (c2.R - c1.R) * amount, 0, 255);
        int g = (int)Math.Clamp(c1.G + (c2.G - c1.G) * amount, 0, 255);
        int b = (int)Math.Clamp(c1.B + (c2.B - c1.B) * amount, 0, 255);
        return Color.FromArgb(r, g, b);
    }
}

/// <summary>
/// Double-buffered Windows 11 Fluent rounded card container with smooth anti-aliased border.
/// </summary>
public sealed class RoundedPanel : Panel
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 10;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FillColor { get; set; } = Color.FromArgb(244, 246, 250);

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BorderColor { get; set; } = Color.FromArgb(224, 228, 235);

    public RoundedPanel()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor,
            true);
        BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        if (rect.Width <= 2 || rect.Height <= 2) return;

        using var path = FluentGraphics.CreateRoundedRect(rect, CornerRadius);
        using var fill = new SolidBrush(FillColor);
        using var pen = new Pen(BorderColor, 1f);
        g.FillPath(fill, path);
        g.DrawPath(pen, path);
    }
}

/// <summary>
/// Anti-aliased Windows 11 Fluent rounded button with smooth ClearType font rendering and hover/press states.
/// </summary>
public sealed class RoundedButton : Button
{
    private bool _hovered;
    private bool _pressed;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 6;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsPrimary { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color ButtonFillColor { get; set; } = Color.White;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color ButtonBorderColor { get; set; } = Color.FromArgb(215, 220, 228);

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color ButtonTextColor { get; set; } = Color.FromArgb(30, 34, 42);

    public RoundedButton()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw,
            true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        Height = 34;
    }

    public void ApplyFluentPalette(ThemePalette p)
    {
        if (IsPrimary)
        {
            ButtonFillColor = p.BadgeSelected;
            ButtonBorderColor = p.BadgeSelected;
            ButtonTextColor = p.BadgeSelectedText;
        }
        else
        {
            ButtonFillColor = p.BadgeNormal;
            ButtonBorderColor = p.Border;
            ButtonTextColor = p.Text;
        }
        Invalidate();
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
        _pressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        base.OnMouseDown(mevent);
        if (mevent.Button == MouseButtons.Left)
        {
            _pressed = true;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        base.OnMouseUp(mevent);
        _pressed = false;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        Graphics g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        Color parentBg = Parent?.BackColor ?? SystemColors.Control;
        if (parentBg == Color.Transparent) parentBg = SystemColors.Control;
        g.Clear(parentBg);

        Color fill = ButtonFillColor;
        if (_pressed)
        {
            fill = FluentGraphics.Blend(fill, Color.Black, IsPrimary ? 0.16f : 0.08f);
        }
        else if (_hovered)
        {
            fill = IsPrimary
                ? FluentGraphics.Blend(fill, Color.White, 0.10f)
                : FluentGraphics.Blend(fill, Color.FromArgb(0, 103, 192), 0.07f);
        }

        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        if (rect.Width > 2 && rect.Height > 2)
        {
            using var path = FluentGraphics.CreateRoundedRect(rect, CornerRadius);
            using var brush = new SolidBrush(fill);
            using var pen = new Pen(ButtonBorderColor, 1f);
            g.FillPath(brush, path);
            g.DrawPath(pen, path);
        }

        TextRenderer.DrawText(
            g,
            Text,
            Font,
            ClientRectangle,
            ButtonTextColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>
/// Rounded Fluent pill badge with smooth ClearType text (e.g., "44,000+ words").
/// </summary>
public sealed class RoundedBadgeLabel : Label
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 8;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color PillFillColor { get; set; } = Color.FromArgb(230, 242, 253);

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color PillTextColor { get; set; } = Color.FromArgb(0, 103, 192);

    public RoundedBadgeLabel()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw,
            true);
        AutoSize = true;
        Padding = new Padding(10, 4, 10, 4);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        Color parentBg = Parent?.BackColor ?? SystemColors.Control;
        if (parentBg == Color.Transparent) parentBg = SystemColors.Control;
        g.Clear(parentBg);

        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        if (rect.Width > 2 && rect.Height > 2)
        {
            using var path = FluentGraphics.CreateRoundedRect(rect, CornerRadius);
            using var brush = new SolidBrush(PillFillColor);
            g.FillPath(brush, path);
        }

        TextRenderer.DrawText(
            g,
            Text,
            Font,
            ClientRectangle,
            PillTextColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

/// <summary>
/// Smooth ClearType-rendered multi-line label that wraps Khmer text cleanly without clipping Coeng subscripts.
/// </summary>
public sealed class SmoothLabel : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool SingleLineEllipsis { get; set; }

    public SmoothLabel()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor,
            true);
        BackColor = Color.Transparent;
        TabStop = false;
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        TextFormatFlags flags = SingleLineEllipsis
            ? TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine
            : TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;

        TextRenderer.DrawText(g, Text, Font, ClientRectangle, ForeColor, flags);
    }
}
