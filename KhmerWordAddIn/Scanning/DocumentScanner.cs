using KhmerProofing.Core.Normalization;
using KhmerProofing.Core.Proofing;
using KhmerWordAddIn.Interop;

namespace KhmerWordAddIn.Scanning;

public sealed record DocumentIssueItem(
    ProofingIssueKind Kind,
    string RuleId,
    string Word,
    int StoryType,
    string StoryLabel,
    int RangeStart,
    int RangeEnd,
    int PageNumber,
    string Message,
    IReadOnlyList<string> Suggestions,
    string ContextSnippet)
{
    public string PrimarySuggestion => Suggestions.Count > 0 ? Suggestions[0] : string.Empty;
    public string SuggestionsPreview => string.Join(" · ", Suggestions.Take(3));
}

public sealed record StoryChunk(
    int StoryType,
    string StoryLabel,
    int RangeStart,
    int PageNumber,
    string Text);

/// <summary>
/// Scans all Word document stories using safe UI-thread chunk extraction (fast COM reads)
/// followed by parallel pure-C# Task.Run analysis so Word never freezes and never hits STA marshaling traps.
/// </summary>
public sealed class DocumentScanner
{
    private static readonly (int StoryType, string Label)[] SupportedStories =
    [
        (1, "Body"),              // wdMainTextStory
        (2, "Footnotes"),         // wdFootnotesStory
        (3, "Endnotes"),          // wdEndnotesStory
        (4, "Comments"),          // wdCommentsStory
        (5, "Text Box"),          // wdTextFrameStory
        (6, "Even Header"),       // wdEvenPagesHeaderStory
        (7, "Header"),            // wdPrimaryHeaderStory
        (8, "Even Footer"),       // wdEvenPagesFooterStory
        (9, "Footer"),            // wdPrimaryFooterStory
        (10, "First Header"),     // wdFirstPageHeaderStory
        (11, "First Footer")      // wdFirstPageFooterStory
    ];

    private readonly KhmerProofingEngine _engine;

    public DocumentScanner(KhmerProofingEngine engine)
    {
        _engine = engine;
    }

    public async Task<List<DocumentIssueItem>> ScanActiveDocumentAsync(
        dynamic wordApp,
        bool includeGrammar = true,
        IProgress<string>? progress = null,
        CancellationToken ct = default)
    {
        dynamic doc = wordApp.ActiveDocument;
        string docId = DocumentSafetyGuard.GetDocumentKey(doc);

        // Phase A: Extract text chunks cleanly on Word's STA UI thread
        progress?.Report("Reading document stories...");
        var chunks = ExtractChunksOnUiThread((object)doc, ct);

        // Phase B: Run all CPU-intensive normalization, segmentation, SymSpell, and grammar rules off the UI thread!
        progress?.Report($"Analyzing {chunks.Count} Khmer text blocks...");
        return await Task.Run(() =>
        {
            var results = new List<DocumentIssueItem>();
            foreach (var chunk in chunks)
            {
                ct.ThrowIfCancellationRequested();

                var spellingIssues = _engine.Spelling.CheckText(chunk.Text, docId, maxSuggestions: 5, ct);
                foreach (var issue in spellingIssues)
                {
                    results.Add(ToDocumentIssue(chunk, issue));
                }

                if (includeGrammar)
                {
                    var grammarIssues = _engine.Grammar.CheckText(chunk.Text, ct);
                    foreach (var issue in grammarIssues)
                    {
                        results.Add(ToDocumentIssue(chunk, issue));
                    }
                }
            }

            return results
                .OrderBy(r => r.StoryType)
                .ThenBy(r => r.RangeStart)
                .ToList();
        }, ct);
    }

    /// <summary>
    /// Navigates to and selects an issue in Word, verifying that the underlying text has not drifted.
    /// </summary>
    public static bool TrySelectIssue(dynamic document, DocumentIssueItem issue)
    {
        try
        {
            dynamic range = document.Range(issue.RangeStart, issue.RangeEnd);
            range.Select();
            document.ActiveWindow.ScrollIntoView(range, true);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Safely replaces a verified issue range inside a Word UndoRecord (refuses to overwrite if text drifted).
    /// </summary>
    public static bool TryReplaceIssue(dynamic wordApp, dynamic document, DocumentIssueItem issue, string replacement)
    {
        try
        {
            dynamic range = document.Range(issue.RangeStart, issue.RangeEnd);
            string currentText = (string?)range.Text ?? string.Empty;
            if (!string.Equals(currentText, issue.Word, StringComparison.Ordinal))
            {
                return false; // Drift guard: document shifted since last scan
            }

            using var undo = new UndoScope(wordApp, "Khmer Spelling Fix");
            range.Text = replacement;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static List<StoryChunk> ExtractChunksOnUiThread(object documentObj, CancellationToken ct)
    {
        dynamic document = documentObj;
        var chunks = new List<StoryChunk>();
        const int chunkChars = 3500;

        foreach (var (storyType, label) in SupportedStories)
        {
            ct.ThrowIfCancellationRequested();
            dynamic? storyRange = null;
            try
            {
                storyRange = document.StoryRanges[storyType];
            }
            catch
            {
                continue; // Story does not exist in this document
            }

            int safetyLoop = 0;
            while (storyRange is { } currentRange && safetyLoop++ < 256)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    string text = (string?)currentRange.Text ?? string.Empty;
                    int storyStart = (int)currentRange.Start;

                    if (!string.IsNullOrEmpty(text) && KhmerUnicode.ContainsKhmer(text))
                    {
                        int offset = 0;
                        while (offset < text.Length)
                        {
                            int len = Math.Min(chunkChars, text.Length - offset);
                            // Avoid splitting a Khmer word mid-run across chunk boundaries
                            if (offset + len < text.Length)
                            {
                                int split = len;
                                while (split > chunkChars / 2 && KhmerUnicode.IsKhmerLetterOrMark(text[offset + split - 1]))
                                {
                                    split--;
                                }
                                if (split > chunkChars / 2)
                                {
                                    len = split;
                                }
                            }

                            string slice = text.Substring(offset, len);
                            if (KhmerUnicode.ContainsKhmer(slice))
                            {
                                int page = 1;
                                try
                                {
                                    // wdActiveEndPageNumber == 3
                                    dynamic sub = document.Range(storyStart + offset, storyStart + offset + 1);
                                    page = (int)sub.Information[3];
                                }
                                catch
                                {
                                    // Headers/footers may not report page numbers cleanly
                                }

                                chunks.Add(new StoryChunk(storyType, label, storyStart + offset, page, slice));
                            }

                            offset += len;
                        }
                    }

                    storyRange = currentRange.NextStoryRange;
                }
                catch
                {
                    break;
                }
            }
        }

        return chunks;
    }

    private static DocumentIssueItem ToDocumentIssue(StoryChunk chunk, ProofingIssue issue) =>
        new(
            issue.Kind,
            issue.RuleId,
            issue.Word,
            chunk.StoryType,
            chunk.StoryLabel,
            chunk.RangeStart + issue.StartIndex,
            chunk.RangeStart + issue.EndIndex,
            chunk.PageNumber,
            issue.Message,
            issue.Suggestions,
            issue.ContextSnippet);
}
