namespace KhmerWordAddIn.Interop;

public sealed record HighlightRecord(int StoryType, int Start, int End, int OriginalHighlightIndex);

/// <summary>
/// Tracks temporary spellcheck highlights/underlines applied to Word documents and strips them
/// cleanly on Clear Highlights, BeforeSave, BeforePrint, and BeforeClose so temporary markers
/// never pollute saved .docx files or printed PDFs.
/// </summary>
public sealed class DocumentSafetyGuard
{
    private readonly Dictionary<string, List<HighlightRecord>> _highlightsByDoc = new(StringComparer.OrdinalIgnoreCase);

    public static bool IsTrackChangesEnabled(dynamic? document)
    {
        if (document == null) return false;
        try
        {
            return (bool)document.TrackRevisions;
        }
        catch
        {
            return false;
        }
    }

    public static string GetDocumentKey(dynamic? document)
    {
        if (document == null) return string.Empty;
        try
        {
            string fullName = (string)document.FullName;
            return string.IsNullOrEmpty(fullName) ? (string)document.Name : fullName;
        }
        catch
        {
            return string.Empty;
        }
    }

    public void ApplySafeHighlight(dynamic wordApp, dynamic document, int storyType, int start, int end, int wdColorIndex = 7 /* wdYellow */)
    {
        // Never mutate document formatting when Track Changes is active (avoids fake tracked revisions)
        if (IsTrackChangesEnabled(document)) return;

        try
        {
            dynamic story = document.StoryRanges[storyType];
            dynamic range = document.Range(start, end);
            int original = (int)range.HighlightColorIndex;
            range.HighlightColorIndex = wdColorIndex;

            string key = GetDocumentKey(document);
            if (!_highlightsByDoc.TryGetValue(key, out var list))
            {
                list = new List<HighlightRecord>();
                _highlightsByDoc[key] = list;
            }
            list.Add(new HighlightRecord(storyType, start, end, original));
        }
        catch
        {
            // Ignore read-only or detached range errors
        }
    }

    public void ClearAllHighlights(dynamic wordApp, dynamic document)
    {
        string key = GetDocumentKey(document);
        if (!_highlightsByDoc.TryGetValue(key, out var list) || list.Count == 0) return;

        using var undo = new UndoScope(wordApp, "Clear Khmer Highlights");
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var rec = list[i];
            try
            {
                dynamic range = document.Range(rec.Start, rec.End);
                range.HighlightColorIndex = rec.OriginalHighlightIndex;
            }
            catch
            {
                // Ignore if user deleted the range
            }
        }
        list.Clear();
    }
}
