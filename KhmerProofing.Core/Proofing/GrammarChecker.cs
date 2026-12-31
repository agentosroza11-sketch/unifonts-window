using System.Text.RegularExpressions;
using KhmerProofing.Core.Conversion;
using KhmerProofing.Core.Normalization;

namespace KhmerProofing.Core.Proofing;

/// <summary>
/// Rule-based Khmer grammar, orthography, and document style checker.
/// </summary>
public sealed partial class GrammarChecker
{
    private readonly KhmerSegmenter _segmenter;

    public int LongUnbrokenKhmerThreshold { get; set; } = 45;

    public GrammarChecker(KhmerSegmenter segmenter)
    {
        _segmenter = segmenter;
    }

    public List<ProofingIssue> CheckText(string text, CancellationToken ct = default)
    {
        var issues = new List<ProofingIssue>();
        if (string.IsNullOrEmpty(text) || !KhmerUnicode.ContainsKhmer(text))
        {
            return issues;
        }

        CheckDuplicateWords(text, issues, ct);
        CheckRepeatedPunctuation(text, issues, ct);
        CheckMixedScriptTokens(text, issues, ct);
        CheckMixedNumerals(text, issues, ct);
        CheckLekTooSpacing(text, issues, ct);
        CheckLongUnbrokenKhmerRuns(text, issues, ct);

        return issues;
    }

    private void CheckDuplicateWords(string text, List<ProofingIssue> issues, CancellationToken ct)
    {
        var spans = _segmenter.SegmentWithSpans(text);
        for (int i = 1; i < spans.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var prev = spans[i - 1];
            var cur = spans[i];
            if (!prev.IsKhmer || !cur.IsKhmer) continue;
            if (prev.Normalized.Length < 2) continue;

            // Check if separated only by whitespace (e.g., "ខ្ញុំ ខ្ញុំ")
            string between = text.Substring(prev.EndIndex, cur.StartIndex - prev.EndIndex);
            if (between.Length > 0 && between.All(char.IsWhiteSpace) && prev.Normalized == cur.Normalized)
            {
                int totalLen = cur.EndIndex - prev.StartIndex;
                string dup = text.Substring(prev.StartIndex, totalLen);
                issues.Add(new ProofingIssue(
                    ProofingIssueKind.Grammar,
                    "KM_DUPLICATE_WORD",
                    dup,
                    prev.StartIndex,
                    totalLen,
                    $"Repeated Khmer word '{cur.Text}'.",
                    [prev.Text],
                    SpellingChecker.ExtractContext(text, prev.StartIndex, totalLen)));
            }
        }
    }

    private static void CheckRepeatedPunctuation(string text, List<ProofingIssue> issues, CancellationToken ct)
    {
        foreach (Match m in RepeatedPunctRegex().Matches(text))
        {
            ct.ThrowIfCancellationRequested();
            string single = m.Value[0].ToString();
            issues.Add(new ProofingIssue(
                ProofingIssueKind.Grammar,
                "KM_REPEATED_PUNCT",
                m.Value,
                m.Index,
                m.Length,
                $"Repeated Khmer punctuation '{m.Value}'.",
                [single],
                SpellingChecker.ExtractContext(text, m.Index, m.Length)));
        }
    }

    private static void CheckMixedScriptTokens(string text, List<ProofingIssue> issues, CancellationToken ct)
    {
        foreach (Match m in MixedScriptRegex().Matches(text))
        {
            ct.ThrowIfCancellationRequested();
            issues.Add(new ProofingIssue(
                ProofingIssueKind.Grammar,
                "KM_MIXED_SCRIPT",
                m.Value,
                m.Index,
                m.Length,
                $"Khmer and Latin scripts are joined without a space in '{m.Value}'.",
                Array.Empty<string>(),
                SpellingChecker.ExtractContext(text, m.Index, m.Length)));
        }
    }

    private static void CheckMixedNumerals(string text, List<ProofingIssue> issues, CancellationToken ct)
    {
        // Check paragraph by paragraph for mixed Khmer & Arabic numerals
        int offset = 0;
        foreach (string para in text.Split('\n'))
        {
            ct.ThrowIfCancellationRequested();
            if (KhmerUnicode.ContainsKhmer(para) && NumberNormalizer.HasMixedNumerals(para))
            {
                foreach (Match m in ArabicNumberRegex().Matches(para))
                {
                    issues.Add(new ProofingIssue(
                        ProofingIssueKind.Grammar,
                        "KM_MIXED_NUMERALS",
                        m.Value,
                        offset + m.Index,
                        m.Length,
                        $"Mixed Arabic numeral '{m.Value}' inside Khmer paragraph with Khmer numerals.",
                        [NumberNormalizer.ToKhmerDigits(m.Value)],
                        SpellingChecker.ExtractContext(text, offset + m.Index, m.Length)));
                }
            }
            offset += para.Length + 1;
        }
    }

    private static void CheckLekTooSpacing(string text, List<ProofingIssue> issues, CancellationToken ct)
    {
        // Standard Khmer typography: space before ៗ (Lek Too) if preceded directly by Khmer without space, or double spaces
        foreach (Match m in DoubleSpaceBeforePunctRegex().Matches(text))
        {
            ct.ThrowIfCancellationRequested();
            issues.Add(new ProofingIssue(
                ProofingIssueKind.Grammar,
                "KM_PUNCT_SPACING",
                m.Value,
                m.Index,
                m.Length,
                "Extra spaces before Khmer punctuation.",
                [m.Value.TrimStart()],
                SpellingChecker.ExtractContext(text, m.Index, m.Length)));
        }
    }

    private void CheckLongUnbrokenKhmerRuns(string text, List<ProofingIssue> issues, CancellationToken ct)
    {
        int i = 0;
        while (i < text.Length)
        {
            ct.ThrowIfCancellationRequested();
            if (KhmerUnicode.IsKhmerLetterOrMark(text[i]))
            {
                int start = i;
                while (i < text.Length && KhmerUnicode.IsKhmerLetterOrMark(text[i]))
                {
                    i++;
                }

                int len = i - start;
                if (len >= LongUnbrokenKhmerThreshold)
                {
                    string run = text.Substring(start, len);
                    string withZwsp = _segmenter.InsertWordBreakZwsp(run);
                    if (withZwsp != run)
                    {
                        issues.Add(new ProofingIssue(
                            ProofingIssueKind.Grammar,
                            "KM_UNBROKEN_LINEWRAP",
                            run,
                            start,
                            len,
                            "Long Khmer text without word breaks (may wrap awkwardly in Word). Insert invisible ZWSP word breaks.",
                            [withZwsp],
                            SpellingChecker.ExtractContext(text, start, Math.Min(len, 24))));
                    }
                }
            }
            else
            {
                i++;
            }
        }
    }

    [GeneratedRegex(@"([។៕ៗ៖])\1+")]
    private static partial Regex RepeatedPunctRegex();

    [GeneratedRegex(@"([\u1780-\u17D3]+[A-Za-z]+|[A-Za-z]+[\u1780-\u17D3]+)")]
    private static partial Regex MixedScriptRegex();

    [GeneratedRegex(@"\d+(?:[,\.]\d+)*")]
    private static partial Regex ArabicNumberRegex();

    [GeneratedRegex(@" {2,}[។៕៖]")]
    private static partial Regex DoubleSpaceBeforePunctRegex();
}
