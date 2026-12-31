using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using KhmerProofing.Core.Calendar;
using KhmerProofing.Core.Conversion;
using KhmerProofing.Core.Normalization;
using KhmerProofing.Core.Proofing;
using KhmerWordAddIn.Interop;
using KhmerWordAddIn.Monitoring;
using KhmerWordAddIn.Scanning;
using KhmerWordAddIn.UI;

namespace KhmerWordAddIn;

/// <summary>
/// Main .NET 10 COM Add-in entry point for Microsoft Word (IDTExtensibility2 + IRibbonExtensibility).
/// Uses zero VSTO runtime, instant non-blocking background warm-up, custom Fluent Ribbon icons,
/// event-driven zero-idle-polling live suggestions, and native Word-owned docked tool windows.
/// </summary>
[ComVisible(true)]
[Guid("69F87C44-8E22-4B79-9D7A-1035E6A1A200")]
[ProgId("Unifonts.KhmerWordAddIn")]
[ClassInterface(ClassInterfaceType.AutoDual)]
public sealed class KhmerWordAddInConnect : IDTExtensibility2, IRibbonExtensibility
{
    private dynamic? _wordApp;
    private Task<KhmerProofingEngine>? _engineInitTask;
    private KhmerProofingEngine? _engine;
    private DocumentScanner? _scanner;
    private KhmerInputMonitor? _inputMonitor;
    private readonly DocumentSafetyGuard _safetyGuard = new();

    private ReviewTaskPaneHost? _reviewPane;
    private DockedToolWindow? _reviewWindow;

    private DictionaryTaskPaneHost? _dictionaryPane;
    private DockedToolWindow? _dictionaryWindow;

    public void OnConnection(object Application, ext_ConnectMode ConnectMode, object AddInInst, ref Array custom)
    {
        _wordApp = Application;
        ComMessageFilter.Register();

        // Single lazy background warm-up: loads ALL *.csv dictionaries from the Add-in DLL Resources directory (not WINWORD.EXE!)
        _engineInitTask = Task.Run(() =>
        {
            try
            {
                string? addInDir = Path.GetDirectoryName(typeof(KhmerWordAddInConnect).Assembly.Location);
                string? resourcesDir = addInDir != null
                    ? Path.Combine(addInDir, "Resources")
                    : null;
                var eng = KhmerProofingEngine.CreateDefault(externalCsvDictionaryPath: resourcesDir);
                _engine = eng;
                _scanner = new DocumentScanner(eng);
                return eng;
            }
            catch (Exception ex)
            {
                LogError("EngineInit", ex);
                throw;
            }
        });
    }

    public void OnStartupComplete(ref Array custom)
    {
        // Start lightweight event-driven hook immediately WITHOUT blocking on engine initialization
        if (_wordApp is object appObj)
        {
            _inputMonitor = new KhmerInputMonitor(appObj, () => _engine);
            _inputMonitor.Start();
        }
    }

    public void OnAddInsUpdate(ref Array custom) { }

    public void OnBeginShutdown(ref Array custom) => Cleanup();

    public void OnDisconnection(ext_DisconnectMode RemoveMode, ref Array custom) => Cleanup();

    public string GetCustomUI(string RibbonID)
    {
        var asm = Assembly.GetExecutingAssembly();
        string? resName = asm.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("Ribbon.xml", StringComparison.OrdinalIgnoreCase));

        if (resName == null) return string.Empty;
        using Stream? stream = asm.GetManifestResourceStream(resName);
        if (stream == null) return string.Empty;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    // --- Ribbon Callbacks ---

    public void OnRibbonLoad(object ribbonUI) { }

    public object? GetRibbonImage(object control)
    {
        try
        {
            dynamic ctrl = control;
            string id = (string)ctrl.Id;
            return RibbonIconFactory.CreatePictureDisp(id);
        }
        catch (Exception ex)
        {
            LogError("GetRibbonImage", ex);
            return null;
        }
    }

    public bool GetAutoSuggestPressed(object control) => _inputMonitor?.AutoSuggestEnabled ?? true;

    public void OnToggleAutoSuggest(object control, bool pressed)
    {
        if (_inputMonitor != null)
        {
            _inputMonitor.AutoSuggestEnabled = pressed;
            if (!pressed) _inputMonitor.HidePopup();
        }
    }

    public bool GetTransliterationPressed(object control) => _inputMonitor?.TransliterationModeEnabled ?? false;

    public void OnToggleTransliteration(object control, bool pressed)
    {
        if (_inputMonitor != null)
        {
            _inputMonitor.TransliterationModeEnabled = pressed;
        }
    }

    public void OnCheckDocument(object control)
    {
        try
        {
            EnsureEngineReadySync();
            object? appObj = _wordApp;
            if (appObj == null || _scanner == null) return;

            EnsureReviewWindowCreated();
            _reviewWindow?.ShowDockedToWord(GetActiveWordHwnd());
            _reviewPane?.SetStatus("Scanning document...");

            var pane = _reviewPane;
            var scanner = _scanner;
            var progress = new Progress<string>(msg =>
            {
                if (pane != null && !pane.IsDisposed && pane.IsHandleCreated)
                {
                    pane.BeginInvoke(() => pane.SetStatus(msg));
                }
            });

            _ = scanner.ScanActiveDocumentAsync(appObj, true, progress).ContinueWith(t =>
            {
                if (pane == null || pane.IsDisposed || !pane.IsHandleCreated) return;
                pane.BeginInvoke(() =>
                {
                    if (t.IsFaulted)
                    {
                        var ex = t.Exception?.GetBaseException() ?? new Exception("Unknown scan error");
                        LogError("OnCheckDocument", ex);
                        pane.SetStatus($"Scan error: {ex.Message}");
                    }
                    else if (!t.IsCanceled)
                    {
                        pane.SetIssues(t.Result);
                    }
                });
            }, TaskScheduler.Default);
        }
        catch (Exception ex)
        {
            LogError("OnCheckDocument", ex);
            _reviewPane?.SetStatus($"Scan error: {ex.Message}");
        }
    }

    public void OnToggleReviewPane(object control)
    {
        try
        {
            EnsureEngineReadySync();
            EnsureReviewWindowCreated();
            _reviewWindow?.ToggleForWord(GetActiveWordHwnd());
        }
        catch (Exception ex)
        {
            LogError("OnToggleReviewPane", ex);
            MessageBox.Show($"Could not open Review Pane:\n{ex.Message}", "Unifonts Khmer Proofing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    public void OnToggleDictionaryPane(object control)
    {
        try
        {
            EnsureEngineReadySync();
            EnsureDictionaryWindowCreated();
            _dictionaryWindow?.ToggleForWord(GetActiveWordHwnd());
        }
        catch (Exception ex)
        {
            LogError("OnToggleDictionaryPane", ex);
            MessageBox.Show($"Could not open Khmer Dictionary:\n{ex.Message}", "Unifonts Khmer Proofing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    public void OnClearHighlights(object control)
    {
        if (_wordApp == null) return;
        try
        {
            _safetyGuard.ClearAllHighlights(_wordApp, _wordApp.ActiveDocument);
        }
        catch (Exception ex)
        {
            LogError("OnClearHighlights", ex);
        }
    }

    public void OnFixUnicode(object control)
    {
        TransformSelectionOrDocument("Fix Khmer Coeng & Unicode", KhmerNormalizer.NormalizeDocumentText);
    }

    public void OnFixWordWrap(object control)
    {
        try
        {
            var eng = EnsureEngineReadySync();
            TransformSelectionOrDocument("Fix Khmer Word Wrap (ZWSP)", eng.Segmenter.InsertWordBreakZwsp);
        }
        catch (Exception ex)
        {
            LogError("OnFixWordWrap", ex);
        }
    }

    public void OnConvertLegacy(object control)
    {
        TransformSelectionOrDocument("Convert Limon/ABC to Khmer Unicode", LegacyFontConverter.ConvertLimonToUnicode, setFontName: "Khmer OS Siemreap");
    }

    public void OnToKhmerDigits(object control)
    {
        TransformSelectionOrDocument("Convert to Khmer Numerals", NumberNormalizer.ToKhmerDigits);
    }

    public void OnNumberToWords(object control)
    {
        TransformSelectionOrDocument("Convert Number to Khmer Words", NumberNormalizer.ToKhmerWords);
    }

    public void OnInsertKhmerDate(object control)
    {
        if (_wordApp == null) return;
        try
        {
            var lunar = KhmerLunarCalendar.FromGregorian(DateOnly.FromDateTime(DateTime.Today));
            using var undo = new UndoScope(_wordApp, "Insert Official Khmer Date");
            _wordApp.Selection.TypeText(lunar.FormatOfficialWithSolar());
        }
        catch (Exception ex)
        {
            LogError("OnInsertKhmerDate", ex);
        }
    }

    public void OnInsertOfficialHeader(object control)
    {
        if (_wordApp == null) return;
        try
        {
            var spec = OfficialHeaderBuilder.CreateFormalHeader(DateOnly.FromDateTime(DateTime.Today));
            using var undo = new UndoScope(_wordApp, "Insert Official Cambodian Header");
            dynamic sel = _wordApp.Selection;

            sel.ParagraphFormat.Alignment = 1; // wdAlignParagraphCenter
            sel.Font.Name = spec.HeadingFontName;
            sel.Font.Size = 12;
            sel.TypeText(spec.KingdomLine);
            sel.TypeParagraph();

            sel.TypeText(spec.MottoLine);
            sel.TypeParagraph();

            sel.Font.Name = spec.OrnamentFontName;
            sel.Font.Size = 18;
            sel.TypeText(spec.TacteingOrnament);
            sel.TypeParagraph();

            sel.Font.Name = spec.BodyFontName;
            sel.Font.Size = 11;
            sel.ParagraphFormat.Alignment = 2; // wdAlignParagraphRight
            sel.TypeText(spec.DateLine);
            sel.TypeParagraph();
            sel.ParagraphFormat.Alignment = 0; // wdAlignParagraphLeft
        }
        catch (Exception ex)
        {
            LogError("OnInsertOfficialHeader", ex);
        }
    }

    // --- Helpers ---

    private KhmerProofingEngine EnsureEngineReadySync()
    {
        if (_engine != null) return _engine;
        if (_engineInitTask != null) return _engineInitTask.GetAwaiter().GetResult();

        string? addInDir = Path.GetDirectoryName(typeof(KhmerWordAddInConnect).Assembly.Location);
        string? resourcesDir = addInDir != null
            ? Path.Combine(addInDir, "Resources")
            : null;
        _engine = KhmerProofingEngine.CreateDefault(externalCsvDictionaryPath: resourcesDir);
        _scanner = new DocumentScanner(_engine);
        return _engine;
    }

    private IntPtr GetActiveWordHwnd()
    {
        try
        {
            if (_wordApp is { } app)
            {
                object? winObj = app.ActiveWindow;
                if (winObj != null)
                {
                    dynamic win = winObj;
                    int hwnd = (int)win.Hwnd;
                    if (hwnd != 0) return new IntPtr(hwnd);
                }
            }
        }
        catch
        {
            // Fallback to foreground window
        }

        return GetForegroundWindow();
    }

    private void TransformSelectionOrDocument(string undoName, Func<string, string> transform, string? setFontName = null)
    {
        if (_wordApp == null) return;
        try
        {
            dynamic sel = _wordApp.Selection;
            dynamic targetRange = ((int)sel.Type == 1) ? _wordApp.ActiveDocument.Content : sel.Range;
            string original = (string?)targetRange.Text ?? string.Empty;
            if (string.IsNullOrEmpty(original)) return;

            string updated = transform(original);
            if (string.Equals(original, updated, StringComparison.Ordinal)) return;

            using var undo = new UndoScope(_wordApp, undoName);
            targetRange.Text = updated;
            if (!string.IsNullOrEmpty(setFontName))
            {
                targetRange.Font.Name = setFontName;
            }
        }
        catch (Exception ex)
        {
            LogError(undoName, ex);
        }
    }

    private void EnsureReviewWindowCreated()
    {
        if (_reviewWindow != null && !_reviewWindow.IsDisposed) return;

        _reviewPane = new ReviewTaskPaneHost();
        _reviewPane.RescanRequested += (_, _) => OnCheckDocument(this);
        _reviewPane.GoToRequested += (_, issue) =>
        {
            if (_wordApp is { } app) DocumentScanner.TrySelectIssue(app.ActiveDocument, issue);
        };
        _reviewPane.ReplaceRequested += (_, args) =>
        {
            if (_wordApp is { } app && DocumentScanner.TryReplaceIssue(app, app.ActiveDocument, args.Issue, args.Replacement))
            {
                _engine?.Adaptive.RecordAccepted(args.Replacement);
                _reviewPane.RemoveIssue(args.Issue, args.Replacement.Length);
            }
        };
        _reviewPane.AddToDictionaryRequested += (_, issue) =>
        {
            _engine?.Dictionary.AddOrUpdateUserEntry(issue.Word);
            _reviewPane.RemoveIssue(issue);
        };
        _reviewPane.IgnoreRequested += (_, issue) =>
        {
            string docId = _wordApp is { } app ? DocumentSafetyGuard.GetDocumentKey(app.ActiveDocument) : string.Empty;
            _engine?.Dictionary.IgnoreWord(issue.Word, docId);
            _engine?.Adaptive.RecordIgnored(issue.Word);
            _reviewPane.RemoveIssue(issue);
        };

        _reviewWindow = new DockedToolWindow("Khmer Proofing Review", _reviewPane, preferredWidth: 440);
    }

    private void EnsureDictionaryWindowCreated()
    {
        if (_dictionaryWindow != null && !_dictionaryWindow.IsDisposed)
        {
            _dictionaryPane?.ApplyTheme();
            return;
        }

        _dictionaryPane = new DictionaryTaskPaneHost();
        if (_engine != null)
        {
            _dictionaryPane.Bind(_engine.Dictionary);
        }
        _dictionaryWindow = new DockedToolWindow("Khmer Dictionary", _dictionaryPane, preferredWidth: 480);
    }

    private void Cleanup()
    {
        try
        {
            if (_wordApp is { } app && (int)app.Documents.Count > 0)
            {
                _safetyGuard.ClearAllHighlights(app, app.ActiveDocument);
            }
        }
        catch { }

        _reviewWindow?.ForceClose();
        _dictionaryWindow?.ForceClose();
        _inputMonitor?.Dispose();
        _inputMonitor = null;
        ComMessageFilter.Revoke();
    }

    private static void LogError(string context, Exception ex)
    {
        try
        {
            string dir = KhmerProofingEngine.GetDefaultDataDirectory();
            Directory.CreateDirectory(dir);
            string logPath = Path.Combine(dir, "addin.log");
            File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{context}] {ex}\n");
        }
        catch
        {
            // Never crash Word due to logging
        }
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
}
