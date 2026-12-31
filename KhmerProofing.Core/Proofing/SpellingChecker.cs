using KhmerProofing.Core.Dictionary;
using KhmerProofing.Core.Normalization;

namespace KhmerProofing.Core.Proofing;

public enum ProofingIssueKind
{
    Spelling,
    UnicodeOrder,
    Grammar
}

public sealed record ProofingIssue(
    ProofingIssueKind Kind,
    string RuleId,
    string Word,
    int StartIndex,
    int Length,
    string Message,
    IReadOnlyList<string> Suggestions,
    string ContextSnippet)
{
    public int EndIndex => StartIndex + Length;
}

/// <summary>
/// Full Khmer spelling & Unicode orthography checker combining KhmerNormalizer, KhmerSegmenter,
/// DictionaryRepository, and SuggestionEngine.
/// </summary>
public sealed class SpellingChecker
{
    private readonly DictionaryRepository _repository;
    private readonly KhmerSegmenter _segmenter;
    private readonly SuggestionEngine _suggestions;

    public SpellingChecker(
        DictionaryRepository repository,
        KhmerSegmenter segmenter,
        SuggestionEngine suggestions)
    {
        _repository = repository;
        _segmenter = segmenter;
        _suggestions = suggestions;
    }

    public bool IsCorrectWord(string word, string? documentId = null)
    {
        string norm = KhmerNormalizer.NormalizeForLookup(word);
        if (string.IsNullOrEmpty(norm)) return true;
        if (!KhmerUnicode.ContainsKhmer(norm)) return true;
        return _repository.Contains(norm) || _repository.IsIgnored(norm, documentId);
    }

    public List<ProofingIssue> CheckText(string text, string? documentId = null, int maxSuggestions = 5, CancellationToken ct = default)
    {
        var issues = new List<ProofingIssue>();
        if (string.IsNullOrEmpty(text) || !KhmerUnicode.ContainsKhmer(text))
        {
            return issues;
        }

        // 1. Detect Unicode canonical ordering / dotted-circle bugs first
        var normResult = KhmerNormalizer.NormalizeWithDiagnostics(text, stripZeroWidth: false);
        foreach (var diag in normResult.Diagnostics)
        {
            ct.ThrowIfCancellationRequested();
            var sugg = !string.IsNullOrEmpty(diag.Fixed) && diag.Fixed != diag.Original
                ? new[] { diag.Fixed }
                : Array.Empty<string>();

            issues.Add(new ProofingIssue(
                ProofingIssueKind.UnicodeOrder,
                diag.ReasonCode,
                diag.Original,
                diag.StartIndex,
                diag.Length,
                diag.Message,
                sugg,
                ExtractContext(text, diag.StartIndex, diag.Length)));
        }

        // 2. Segment and validate Khmer words
        var spans = _segmenter.SegmentWithSpans(text);
        string? prevKhmer = null;

        foreach (var span in spans)
        {
            ct.ThrowIfCancellationRequested();
            if (!span.IsKhmer) continue;

            if (!span.IsKnownWord && !_repository.IsIgnored(span.Normalized, documentId))
            {
                var ranked = _suggestions.SuggestSpellingCorrections(span.Normalized, prevKhmer, maxSuggestions);
                var suggWords = ranked.Select(s => s.Word).ToList();

                issues.Add(new ProofingIssue(
                    ProofingIssueKind.Spelling,
                    "KM_SPELLING",
                    span.Text,
                    span.StartIndex,
                    span.Length,
                    $"Possible Khmer misspelling: '{span.Text}'",
                    suggWords,
                    ExtractContext(text, span.StartIndex, span.Length)));
            }

            prevKhmer = span.Normalized;
        }

        return issues;
    }

    internal static string ExtractContext(string text, int start, int length, int radius = 24)
    {
        int ctxStart = Math.Max(0, start - radius);
        int ctxEnd = Math.Min(text.Length, start + length + radius);
        string snippet = text.Substring(ctxStart, ctxEnd - ctxStart)
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Trim();
        return snippet;
    }
}
