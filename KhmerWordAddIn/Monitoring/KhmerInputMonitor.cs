using System.Runtime.InteropServices;
using System.Windows.Forms;
using KhmerProofing.Core.Normalization;
using KhmerProofing.Core.Proofing;
using KhmerWordAddIn.Interop;
using KhmerWordAddIn.UI;

namespace KhmerWordAddIn.Monitoring;

/// <summary>
/// Event-driven, zero-focus-steal Khmer live suggestion monitor for Microsoft Word.
/// Users can keep typing Khmer continuously while horizontal suggestion badges update above the cursor.
/// - Tab: insert selected suggestion
/// - Up / Down (or Alt+1..7): pick another suggestion
/// - Click any badge: insert without stealing focus
/// - Space / Enter / Escape / Left / Right: passes straight to Word (Escape dismisses popup)
/// </summary>
public sealed class KhmerInputMonitor : IDisposable
{
    private const int WH_KEYBOARD = 2;
    private const int VK_BACK = 0x08;
    private const int VK_TAB = 0x09;
    private const int VK_RETURN = 0x0D;
    private const int VK_ESCAPE = 0x1B;
    private const int VK_SPACE = 0x20;
    private const int VK_LEFT = 0x25;
    private const int VK_UP = 0x26;
    private const int VK_RIGHT = 0x27;
    private const int VK_DOWN = 0x28;
    private const int VK_DELETE = 0x2E;
    private const int VK_CONTROL = 0x11;
    private const int VK_MENU = 0x12;

    private readonly dynamic _wordApp;
    private readonly Func<KhmerProofingEngine?> _engineAccessor;
    private SuggestionBadgePopup? _popup;
    private readonly System.Windows.Forms.Timer _debounceTimer;
    private readonly KeyboardProc _hookDelegate;
    private IntPtr _hookHandle = IntPtr.Zero;

    private string _lastContext = string.Empty;
    private int _activeFragmentLength;
    private bool _disposed;

    public bool AutoSuggestEnabled { get; set; } = true;
    public bool TransliterationModeEnabled { get; set; }

    public KhmerInputMonitor(dynamic wordApp, Func<KhmerProofingEngine?> engineAccessor)
    {
        _wordApp = wordApp;
        _engineAccessor = engineAccessor;

        // One-shot 140ms debounce: feels snappy as you type, zero COM polling when idle!
        _debounceTimer = new System.Windows.Forms.Timer { Interval = 140 };
        _debounceTimer.Tick += OnDebounceTick;

        _hookDelegate = OnThreadKeyboardHook;
    }

    public void Start()
    {
        if (_hookHandle == IntPtr.Zero)
        {
            uint threadId = GetCurrentThreadId();
            _hookHandle = SetWindowsHookEx(WH_KEYBOARD, _hookDelegate, IntPtr.Zero, threadId);
        }
    }

    public void Stop()
    {
        _debounceTimer.Stop();
        _popup?.HidePopup();
        if (_hookHandle != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookHandle);
            _hookHandle = IntPtr.Zero;
        }
    }

    public void HidePopup()
    {
        _debounceTimer.Stop();
        _popup?.HidePopup();
    }

    private SuggestionBadgePopup EnsurePopup()
    {
        if (_popup == null || _popup.IsDisposed)
        {
            _popup = new SuggestionBadgePopup();
            _popup.SuggestionChosen += OnSuggestionChosen;
        }
        return _popup;
    }

    private void ScheduleDebounce()
    {
        if (!AutoSuggestEnabled || _disposed) return;
        _debounceTimer.Stop();
        _debounceTimer.Start();
    }

    private void OnDebounceTick(object? sender, EventArgs e)
    {
        _debounceTimer.Stop();

        if (!AutoSuggestEnabled || _disposed)
        {
            _popup?.HidePopup();
            return;
        }

        KhmerProofingEngine? engine = _engineAccessor();
        if (engine == null) return;

        string? textBefore = TryReadTextBeforeCaret(32);
        if (string.IsNullOrEmpty(textBefore))
        {
            _lastContext = string.Empty;
            _popup?.HidePopup();
            return;
        }

        char lastChar = textBefore[^1];
        bool isKhmerTail = KhmerUnicode.IsKhmerLetterOrMark(lastChar);
        bool isLatinTranslitTail = TransliterationModeEnabled && char.IsAsciiLetter(lastChar);
        if (!isKhmerTail && !isLatinTranslitTail)
        {
            _lastContext = string.Empty;
            _popup?.HidePopup();
            return;
        }

        if (string.Equals(textBefore, _lastContext, StringComparison.Ordinal))
        {
            return;
        }
        _lastContext = textBefore;

        var (fragmentLen, items) = ComputeSuggestions(engine, textBefore, isLatinTranslitTail);
        _activeFragmentLength = fragmentLen;

        if (items.Count == 0)
        {
            _popup?.HidePopup();
            return;
        }

        CaretScreenRect caret = CaretPositionResolver.Resolve(_wordApp);
        if (caret.IsValid)
        {
            EnsurePopup().ShowSuggestions(items, caret);
        }
        else
        {
            _popup?.HidePopup();
        }
    }

    private (int FragmentLength, List<string> Items) ComputeSuggestions(
        KhmerProofingEngine engine,
        string textBefore,
        bool isLatinTranslitTail)
    {
        if (isLatinTranslitTail)
        {
            int idx = textBefore.Length - 1;
            while (idx >= 0 && char.IsAsciiLetter(textBefore[idx])) idx--;
            string latin = textBefore[(idx + 1)..];
            if (latin.Length >= 2)
            {
                return (latin.Length, engine.Transliterator.Transliterate(latin, 7));
            }
            return (0, new List<string>());
        }

        var (current, previous) = engine.Segmenter.GetCurrentWordBeforeCursor(textBefore);
        if (current == null || current.Value.Length == 0)
        {
            return (0, new List<string>());
        }

        var suggestions = engine.Suggestions
            .SuggestForTyping(current.Value.Text, previous, max: 7)
            .Select(s => s.Word)
            .ToList();

        return (current.Value.Length, suggestions);
    }

    private string? TryReadTextBeforeCaret(int maxChars)
    {
        try
        {
            dynamic? sel = _wordApp.Selection;
            if (sel == null) return null;

            // wdSelectionIP == 1 (collapsed insertion point only)
            if ((int)sel.Type != 1) return null;

            int end = (int)sel.Range.Start;
            int start = Math.Max(0, end - maxChars);
            if (end <= start) return null;

            dynamic range = sel.Document.Range(start, end);
            return (string?)range.Text;
        }
        catch
        {
            return null;
        }
    }

    private void OnSuggestionChosen(object? sender, string word)
    {
        HidePopup();
        if (string.IsNullOrEmpty(word) || _activeFragmentLength <= 0) return;

        try
        {
            using var undo = new UndoScope(_wordApp, "Khmer Autocomplete");
            dynamic sel = _wordApp.Selection;
            int end = (int)sel.Range.Start;
            int start = Math.Max(0, end - _activeFragmentLength);
            dynamic targetRange = sel.Document.Range(start, end);
            targetRange.Text = word;
            targetRange.Collapse(0); // wdCollapseEnd
            targetRange.Select();

            _engineAccessor()?.Adaptive.RecordAccepted(word);
            _lastContext = string.Empty;
        }
        catch
        {
            // Ignore if selection became read-only
        }
    }

    private IntPtr OnThreadKeyboardHook(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && AutoSuggestEnabled)
        {
            bool isKeyUp = ((long)lParam & (1L << 31)) != 0;
            if (!isKeyUp)
            {
                int vk = wParam.ToInt32();
                bool altDown = (GetKeyState(VK_MENU) & 0x8000) != 0;

                if (_popup is { IsPopupVisible: true } popup)
                {
                    // Alt+1..7 quick-insert without interrupting typing
                    if (altDown && vk >= 0x31 && vk <= 0x37)
                    {
                        if (popup.TryPickByIndex(vk - 0x30)) return (IntPtr)1;
                    }

                    switch (vk)
                    {
                        case VK_ESCAPE:
                            HidePopup();
                            return (IntPtr)1;
                        case VK_TAB:
                            // Tab commits the selected suggestion (standard IME/IDE autocomplete flow!)
                            if ((Control.ModifierKeys & Keys.Shift) != 0)
                            {
                                popup.SelectPrevious();
                                return (IntPtr)1;
                            }
                            if (popup.CommitSelected()) return (IntPtr)1;
                            break;
                        case VK_DOWN:
                            popup.SelectNext();
                            return (IntPtr)1;
                        case VK_UP:
                            popup.SelectPrevious();
                            return (IntPtr)1;
                        case VK_SPACE:
                        case VK_RETURN:
                        case VK_LEFT:
                        case VK_RIGHT:
                            // Hide popup and ALWAYS pass Space/Enter/Left/Right straight through to Word!
                            HidePopup();
                            break;
                        default:
                            // Pass every typing character straight to Word AND refresh suggestions live!
                            if (IsTypingKey(vk)) ScheduleDebounce();
                            break;
                    }
                }
                else
                {
                    if (IsTypingKey(vk))
                    {
                        ScheduleDebounce();
                    }
                }
            }
        }
        return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private static bool IsTypingKey(int vk)
    {
        if ((GetKeyState(VK_CONTROL) & 0x8000) != 0 || (GetKeyState(VK_MENU) & 0x8000) != 0)
        {
            return false;
        }

        // Include VK_PACKET (0xE7) for Unicode IME / Khmer keyboard injection + standard alphanumeric & OEM keys
        return vk == VK_BACK
            || vk == VK_DELETE
            || vk == 0xE7
            || (vk >= 0x30 && vk <= 0x5A)
            || (vk >= 0xBA && vk <= 0xDF);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
        _debounceTimer.Dispose();
        _popup?.Dispose();
    }

    private delegate IntPtr KeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern short GetKeyState(int nVirtKey);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, KeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
}
