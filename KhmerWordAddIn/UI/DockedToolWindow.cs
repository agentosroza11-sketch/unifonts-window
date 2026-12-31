using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using KhmerWordAddIn.Interop;

namespace KhmerWordAddIn.UI;

/// <summary>
/// Word-owned modeless Fluent side tool window hosting AgentosUI-styled WinForms panels
/// (Khmer Dictionary / Review Pane). Syncs Office Dark/Light theme and Windows 11 DWM dark title bar.
/// </summary>
public sealed class DockedToolWindow : Form
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_ROUND = 2;

    private readonly Control _content;
    private readonly int _preferredWidth;
    private bool _allowClose;

    public DockedToolWindow(string title, Control content, int preferredWidth = 440)
    {
        _content = content;
        _preferredWidth = preferredWidth;

        Text = title;
        Font = RibbonIconFactory.CreateAgentOsFont(9.5f);
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        MinimumSize = new Size(360, 460);

        _content.Dock = DockStyle.Fill;
        Controls.Add(_content);

        ApplyTheme();
    }

    public void ApplyTheme()
    {
        var palette = OfficeThemeService.GetPalette();
        BackColor = palette.Surface;
        ForeColor = palette.Text;

        if (IsHandleCreated)
        {
            ApplyDwmTitleBarTheme(palette.Mode == OfficeThemeMode.Dark);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        var palette = OfficeThemeService.GetPalette();
        ApplyDwmTitleBarTheme(palette.Mode == OfficeThemeMode.Dark);
    }

    public void ShowDockedToWord(IntPtr wordHwnd)
    {
        ApplyTheme();
        PositionBesideWord(wordHwnd);

        if (!Visible)
        {
            if (wordHwnd != IntPtr.Zero)
            {
                Show(new Win32WindowWrapper(wordHwnd));
            }
            else
            {
                Show();
            }
        }
        else
        {
            BringToFront();
        }
    }

    public void ToggleForWord(IntPtr wordHwnd)
    {
        if (Visible)
        {
            Hide();
        }
        else
        {
            ShowDockedToWord(wordHwnd);
        }
    }

    public void ForceClose()
    {
        _allowClose = true;
        Close();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_allowClose && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        base.OnFormClosing(e);
    }

    private void ApplyDwmTitleBarTheme(bool dark)
    {
        try
        {
            int useDark = dark ? 1 : 0;
            DwmSetWindowAttribute(Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int));
            int cornerPref = DWMWCP_ROUND;
            DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPref, sizeof(int));
        }
        catch
        {
            // Ignore on older Windows versions
        }
    }

    private void PositionBesideWord(IntPtr wordHwnd)
    {
        if (wordHwnd != IntPtr.Zero && GetWindowRect(wordHwnd, out RECT rect))
        {
            Rectangle wordBounds = Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
            Rectangle workArea = Screen.FromRectangle(wordBounds).WorkingArea;

            int topMargin = 148;
            int height = Math.Max(480, Math.Min(wordBounds.Height - topMargin - 28, workArea.Height - topMargin - 16));
            int width = Math.Min(_preferredWidth, Math.Max(360, workArea.Width / 3));

            int x = Math.Min(wordBounds.Right - width - 12, workArea.Right - width - 8);
            int y = Math.Max(workArea.Top + 40, wordBounds.Top + topMargin);

            Bounds = new Rectangle(Math.Max(workArea.Left, x), y, width, height);
            return;
        }

        Rectangle fallback = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
        Bounds = new Rectangle(fallback.Right - _preferredWidth - 16, fallback.Top + 120, _preferredWidth, Math.Min(680, fallback.Height - 160));
    }

    private sealed class Win32WindowWrapper(IntPtr handle) : IWin32Window
    {
        public IntPtr Handle { get; } = handle;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
}
