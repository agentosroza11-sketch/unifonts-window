using KhmerProofing.Core.Dictionary;
using KhmerProofing.Core.Normalization;
using KhmerProofing.Core.Tokenization;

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
    private readonly KhmerCut? _khmerCut;

    public SpellingChecker(
        DictionaryRepository repository,
        KhmerSegmenter segmenter,
        SuggestionEngine suggestions,
        KhmerCut? khmerCut = null)
    {
        _repository = repository;
        _segmenter = segmenter;
        _suggestions = suggestions;
        _khmerCut = khmerCut;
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

        // 2. Prefer KhmerCut (CRF word tokenizer ported from khmer-nltk) to cut paragraphs into accurate
        //    Khmer words first, then check each word directly against the Khmer Dictionary.
        if (_khmerCut is { HasCrfModel: true })
        {
            CheckWithKhmerCut(text, documentId, maxSuggestions, issues, ct);
            return issues;
        }

        // Fallback when CRF model is unavailable: dictionary-guided segmentation + window recovery
        string? prevKhmer = null;
        int pos = 0;

        while (pos < text.Length)
        {
            ct.ThrowIfCancellationRequested();
            if (!KhmerUnicode.IsKhmerLetterOrMark(text[pos]))
            {
                pos++;
                continue;
            }

            int runStart = pos;
            while (pos < text.Length && KhmerUnicode.IsKhmerLetterOrMark(text[pos]))
            {
                pos++;
            }

            string run = text.Substring(runStart, pos - runStart);
            string runNorm = KhmerNormalizer.NormalizeForLookup(run);
            if (string.IsNullOrEmpty(runNorm))
            {
                continue;
            }

            // Fast path: exact match in Khmer Dictionary or ignored list
            if (_repository.Contains(runNorm) || _repository.IsIgnored(runNorm, documentId))
            {
                prevKhmer = runNorm;
                continue;
            }

            var runSpans = _segmenter.SegmentWithSpans(run);
            int runClusters = KhmerGraphemeCluster.Split(run).Count;

            // Whole-run misspelling check (for space/ZWSP-delimited single words, e.g. ដំណើតការ)
            if (runClusters <= 10 && HasFragmentedOrUnknownSpan(runSpans))
            {
                var wholeSuggestions = _suggestions.SuggestSpellingCorrections(runNorm, prevKhmer, maxSuggestions);
                if (wholeSuggestions.Count > 0)
                {
                    string topNorm = KhmerNormalizer.NormalizeForLookup(wholeSuggestions[0].Word);
                    double topDist = KhmerConfusionMatrix.WeightedDistance(runNorm, topNorm);
                    if (topDist <= 1.5)
                    {
                        issues.Add(new ProofingIssue(
                            ProofingIssueKind.Spelling,
                            "KM_SPELLING",
                            run,
                            runStart,
                            run.Length,
                            $"ពាក្យមិនមានក្នុងវចនានុក្រម៖ '{run}'",
                            wholeSuggestions.Select(s => s.Word).ToList(),
                            ExtractContext(text, runStart, run.Length)));
                        prevKhmer = runNorm;
                        continue;
                    }
                }
            }

            // Continuous multi-word Khmer run (e.g. ដូចជាដំណើតការមិនល្អ)
            int sIdx = 0;
            while (sIdx < runSpans.Count)
            {
                ct.ThrowIfCancellationRequested();
                var span = runSpans[sIdx];
                if (!span.IsKhmer)
                {
                    sIdx++;
                    continue;
                }

                // Check if this position starts an OOV or fragmented sequence that forms a misspelled dictionary word
                bool isOov = !span.IsKnownWord && !_repository.IsIgnored(span.Normalized, documentId);
                bool looksFragmented = isOov
                    || (IsSingleCluster(span.Text) && sIdx + 1 < runSpans.Count &&
                        (!runSpans[sIdx + 1].IsKnownWord || IsSingleCluster(runSpans[sIdx + 1].Text)));

                if (looksFragmented && TryRecoverMisspelledWindow(
                    run,
                    runSpans,
                    sIdx,
                    prevKhmer,
                    documentId,
                    maxSuggestions,
                    out int endSpanExclusive,
                    out string recoveredText,
                    out int recoveredOffset,
                    out List<string> recoveredSuggestions))
                {
                    issues.Add(new ProofingIssue(
                        ProofingIssueKind.Spelling,
                        "KM_SPELLING",
                        recoveredText,
                        runStart + recoveredOffset,
                        recoveredText.Length,
                        $"ពាក្យមិនមានក្នុងវចនានុក្រម៖ '{recoveredText}'",
                        recoveredSuggestions,
                        ExtractContext(text, runStart + recoveredOffset, recoveredText.Length)));

                    prevKhmer = KhmerNormalizer.NormalizeForLookup(recoveredText);
                    sIdx = endSpanExclusive;
                    continue;
                }

                if (isOov)
                {
                    var ranked = _suggestions.SuggestSpellingCorrections(span.Normalized, prevKhmer, maxSuggestions);
                    issues.Add(new ProofingIssue(
                        ProofingIssueKind.Spelling,
                        "KM_SPELLING",
                        span.Text,
                        runStart + span.StartIndex,
                        span.Length,
                        $"ពាក្យមិនមានក្នុងវចនានុក្រម៖ '{span.Text}'",
                        ranked.Select(s => s.Word).ToList(),
                        ExtractContext(text, runStart + span.StartIndex, span.Length)));
                }

                prevKhmer = span.Normalized;
                sIdx++;
            }
        }

        return issues;
    }

    private void CheckWithKhmerCut(
        string text,
        string? documentId,
        int maxSuggestions,
        List<ProofingIssue> issues,
        CancellationToken ct)
    {
        var tokens = _khmerCut!.WordTokenizeWithSpans(text);
        string? prevKhmer = null;

        for (int i = 0; i < tokens.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var tok = tokens[i];
            if (!tok.IsKhmer) continue;

            string norm = KhmerNormalizer.NormalizeForLookup(tok.Text);
            if (string.IsNullOrEmpty(norm)) continue;

            // Exact match in Khmer Dictionary or user/document ignore list
            if (_repository.Contains(norm) || _repository.IsIgnored(norm, documentId))
            {
                prevKhmer = norm;
                continue;
            }

            // Valid Khmer compound (e.g. ការរួបរួម = ការ + រួបរួម, ជាថ្មី = ជា + ថ្មី) where every part is a
            // real dictionary word without any OOV or stray 1-cluster non-word fragments
            if (IsValidDictionaryCompound(tok.Text))
            {
                prevKhmer = norm;
                continue;
            }

            // If an unknown KhmerCut token is immediately followed by an adjacent Khmer token and their
            // combined form matches a single Khmer Dictionary compound (e.g. ដំណើត + ការ -> ដំណើរការ),
            // report the whole misspelled compound for a cleaner 1-click replacement.
            if (i + 1 < tokens.Count && tokens[i + 1].IsKhmer && tokens[i + 1].StartIndex == tok.EndIndex)
            {
                var nextTok = tokens[i + 1];
                string combinedText = tok.Text + nextTok.Text;
                string combinedNorm = KhmerNormalizer.NormalizeForLookup(combinedText);
                if (!string.IsNullOrEmpty(combinedNorm) && !_repository.Contains(combinedNorm) && !_repository.IsIgnored(combinedNorm, documentId))
                {
                    var combinedSugg = _suggestions.SuggestSpellingCorrections(combinedNorm, prevKhmer, maxSuggestions);
                    if (combinedSugg.Count > 0)
                    {
                        string topNorm = KhmerNormalizer.NormalizeForLookup(combinedSugg[0].Word);
                        if (KhmerConfusionMatrix.WeightedDistance(combinedNorm, topNorm) <= 1.25)
                        {
                            issues.Add(new ProofingIssue(
                                ProofingIssueKind.Spelling,
                                "KM_SPELLING",
                                combinedText,
                                tok.StartIndex,
                                combinedText.Length,
                                $"ពាក្យមិនមានក្នុងវចនានុក្រម៖ '{combinedText}'",
                                combinedSugg.Select(s => s.Word).ToList(),
                                ExtractContext(text, tok.StartIndex, combinedText.Length)));
                            prevKhmer = combinedNorm;
                            i++;
                            continue;
                        }
                    }
                }
            }

            var ranked = _suggestions.SuggestSpellingCorrections(norm, prevKhmer, maxSuggestions);
            issues.Add(new ProofingIssue(
                ProofingIssueKind.Spelling,
                "KM_SPELLING",
                tok.Text,
                tok.StartIndex,
                tok.Length,
                $"ពាក្យមិនមានក្នុងវចនានុក្រម៖ '{tok.Text}'",
                ranked.Select(s => s.Word).ToList(),
                ExtractContext(text, tok.StartIndex, tok.Length)));

            prevKhmer = norm;
        }
    }

    private bool IsValidDictionaryCompound(string token)
    {
        var parts = _segmenter.SegmentWithSpans(token);
        if (parts.Count < 2) return false;

        foreach (var p in parts)
        {
            if (!p.IsKhmer) continue;
            if (!p.IsKnownWord) return false;

            // Reject single-cluster fragments unless they are genuine high-frequency standalone morphemes
            if (IsSingleCluster(p.Text))
            {
                if (!_repository.TryGetEntry(p.Normalized, out var entry) || entry.Frequency < 1500)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private bool TryRecoverMisspelledWindow(
        string run,
        List<WordSpan> spans,
        int startIdx,
        string? prevKhmer,
        string? documentId,
        int maxSuggestions,
        out int bestEndExclusive,
        out string bestText,
        out int bestOffset,
        out List<string> bestSuggestions)
    {
        bestEndExclusive = startIdx + 1;
        bestText = string.Empty;
        bestOffset = 0;
        bestSuggestions = new List<string>();

        double bestDist = double.MaxValue;
        int bestSpanCount = 0;

        int maxEnd = Math.Min(spans.Count, startIdx + 4);
        int charStart = spans[startIdx].StartIndex;

        for (int endExcl = startIdx + 2; endExcl <= maxEnd; endExcl++)
        {
            // Ensure contiguous Khmer spans
            if (!spans[endExcl - 1].IsKhmer) break;

            int charEnd = spans[endExcl - 1].EndIndex;
            string slice = run.Substring(charStart, charEnd - charStart);
            if (KhmerGraphemeCluster.Split(slice).Count > 8) break;

            string norm = KhmerNormalizer.NormalizeForLookup(slice);
            if (string.IsNullOrEmpty(norm) || _repository.Contains(norm) || _repository.IsIgnored(norm, documentId))
            {
                continue;
            }

            // Require at least one OOV span or 2+ single-cluster fragments in the window
            int singleOrOovCount = 0;
            bool hasOov = false;
            for (int k = startIdx; k < endExcl; k++)
            {
                if (!spans[k].IsKnownWord)
                {
                    hasOov = true;
                    singleOrOovCount++;
                }
                else if (IsSingleCluster(spans[k].Text))
                {
                    singleOrOovCount++;
                }
            }

            if (!hasOov && singleOrOovCount < 2) continue;

            var suggestions = _suggestions.SuggestSpellingCorrections(norm, prevKhmer, maxSuggestions);
            if (suggestions.Count == 0) continue;

            string topNorm = KhmerNormalizer.NormalizeForLookup(suggestions[0].Word);
            double dist = KhmerConfusionMatrix.WeightedDistance(norm, topNorm);
            int spanCount = endExcl - startIdx;

            if (dist <= 1.35 && (dist < bestDist - 0.05 || (Math.Abs(dist - bestDist) <= 0.05 && spanCount > bestSpanCount)))
            {
                bestDist = dist;
                bestSpanCount = spanCount;
                bestEndExclusive = endExcl;
                bestText = slice;
                bestOffset = charStart;
                bestSuggestions = suggestions.Select(s => s.Word).ToList();
            }
        }

        return bestSuggestions.Count > 0;
    }

    private static bool HasFragmentedOrUnknownSpan(List<WordSpan> spans)
    {
        if (spans.Count == 0) return true;
        foreach (var s in spans)
        {
            if (!s.IsKnownWord || IsSingleCluster(s.Text)) return true;
        }
        return false;
    }

    private static bool IsSingleCluster(string text) =>
        KhmerGraphemeCluster.Split(text).Count <= 1;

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
