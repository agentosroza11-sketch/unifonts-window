using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KhmerWordAddIn.Monitoring;

public readonly record struct CaretScreenRect(Rectangle Bounds, float DpiScale, bool IsValid);

/// <summary>
/// Resolves the screen rectangle of Word's active caret using ActiveWindow.GetPoint(...)
/// (accurate across zoom %, tables, headers/footers, and multi-column layouts) with a Win32
/// GetGUIThreadInfo fallback and Per-Monitor DPI scaling.
/// </summary>
public static class CaretPositionResolver
{
    public static CaretScreenRect Resolve(dynamic? wordApplication)
    {
        if (wordApplication == null)
        {
            return new CaretScreenRect(Rectangle.Empty, 1.0f, false);
        }

        try
        {
            object? activeWindowObj = wordApplication.ActiveWindow;
            object? selectionObj = wordApplication.Selection;
            if (activeWindowObj != null && selectionObj != null)
            {
                dynamic selection = selectionObj;
                object range = selection.Range;
                int left = 0, top = 0, width = 0, height = 0;

                // Word's ActiveWindow.GetPoint populates screen pixels for any visible Range
                object?[] args = [left, top, width, height, range];
                ParameterModifier pm = new(5);
                pm[0] = true;
                pm[1] = true;
                pm[2] = true;
                pm[3] = true;
                pm[4] = false;

                activeWindowObj.GetType().InvokeMember(
                    "GetPoint",
                    BindingFlags.InvokeMethod,
                    null,
                    activeWindowObj,
                    args,
                    [pm],
                    null,
                    null);

                left = Convert.ToInt32(args[0]);
                top = Convert.ToInt32(args[1]);
                width = Math.Max(2, Convert.ToInt32(args[2]));
                height = Math.Max(16, Convert.ToInt32(args[3]));

                float dpiScale = GetWindowDpiScale(GetForegroundWindow());
                return new CaretScreenRect(new Rectangle(left, top, width, height), dpiScale, true);
            }
        }
        catch
        {
            // Range may be scrolled off-screen; fall back to Win32 GUI caret
        }

        return ResolveViaWin32Caret();
    }

    public static Point ComputePopupLocation(CaretScreenRect caret, Size popupSize)
    {
        int gap = (int)Math.Round(8 * caret.DpiScale);
        Rectangle workArea = Screen.FromPoint(new Point(caret.Bounds.Left, caret.Bounds.Top)).WorkingArea;

        // Prefer directly ABOVE the cursor
        int x = caret.Bounds.Left;
        int y = caret.Bounds.Top - popupSize.Height - gap;

        // Fallback BELOW cursor if not enough vertical room above
        if (y < workArea.Top)
        {
            y = caret.Bounds.Bottom + gap;
        }

        // Clamp inside the active monitor's working area
        if (x + popupSize.Width > workArea.Right)
        {
            x = workArea.Right - popupSize.Width - 4;
        }
        if (x < workArea.Left)
        {
            x = workArea.Left + 4;
        }
        if (y + popupSize.Height > workArea.Bottom)
        {
            y = workArea.Bottom - popupSize.Height - 4;
        }

        return new Point(x, y);
    }

    private static CaretScreenRect ResolveViaWin32Caret()
    {
        var info = new GUITHREADINFO { cbSize = Marshal.SizeOf<GUITHREADINFO>() };
        if (GetGUIThreadInfo(0, ref info) && info.hwndCaret != IntPtr.Zero)
        {
            var pt = new POINT { X = info.rcCaret.Left, Y = info.rcCaret.Top };
            if (ClientToScreen(info.hwndCaret, ref pt))
            {
                int w = Math.Max(2, info.rcCaret.Right - info.rcCaret.Left);
                int h = Math.Max(16, info.rcCaret.Bottom - info.rcCaret.Top);
                float dpi = GetWindowDpiScale(info.hwndCaret);
                return new CaretScreenRect(new Rectangle(pt.X, pt.Y, w, h), dpi, true);
            }
        }

        Point cursor = Cursor.Position;
        return new CaretScreenRect(new Rectangle(cursor.X, cursor.Y, 2, 20), 1.0f, false);
    }

    private static float GetWindowDpiScale(IntPtr hwnd)
    {
        try
        {
            if (hwnd != IntPtr.Zero)
            {
                uint dpi = GetDpiForWindow(hwnd);
                if (dpi >= 96) return dpi / 96.0f;
            }
        }
        catch
        {
            // Older Windows without GetDpiForWindow
        }
        return 1.0f;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO lpgui);

    [DllImport("user32.dll")]
    private static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct GUITHREADINFO
    {
        public int cbSize;
        public int flags;
        public IntPtr hwndActive;
        public IntPtr hwndFocus;
        public IntPtr hwndCapture;
        public IntPtr hwndMenuOwner;
        public IntPtr hwndMoveSize;
        public IntPtr hwndCaret;
        public RECT rcCaret;
    }
}
