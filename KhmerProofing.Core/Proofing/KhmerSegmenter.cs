using System.Text;
using KhmerProofing.Core.Dictionary;
using KhmerProofing.Core.Normalization;

namespace KhmerProofing.Core.Proofing;

public readonly record struct WordSpan(
    string Text,
    string Normalized,
    int StartIndex,
    int Length,
    bool IsKhmer,
    bool IsKnownWord)
{
    public int EndIndex => StartIndex + Length;
}

/// <summary>
/// Viterbi dynamic-programming Khmer word segmenter with bigram scoring,
/// unknown-word (OOV) cluster recovery, and ZWSP word-wrap utilities.
/// </summary>
public sealed class KhmerSegmenter
{
    private readonly DictionaryRepository _repository;
    private readonly BigramModel? _bigrams;

    public int MaxWordClusters { get; set; } = 16;

    public KhmerSegmenter(DictionaryRepository repository, BigramModel? bigrams = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _bigrams = bigrams;
    }

    /// <summary>
    /// Segments arbitrary mixed Khmer/Latin/punctuation text into word spans mapped to original indices.
    /// </summary>
    public List<WordSpan> SegmentWithSpans(string text)
    {
        var results = new List<WordSpan>();
        if (string.IsNullOrEmpty(text))
        {
            return results;
        }

        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];

            // Skip whitespace / zero-width / Word table cell markers (\u0007) as boundaries
            if (char.IsWhiteSpace(c) || KhmerUnicode.IsZeroWidth(c) || c == '\u0007')
            {
                i++;
                continue;
            }

            // Contiguous Khmer letter/mark run (may contain internal ZWSP only if caller strips it;
            // explicit ZWSP acts as a soft boundary unless cleaned)
            if (KhmerUnicode.IsKhmerLetterOrMark(c))
            {
                int start = i;
                while (i < text.Length && KhmerUnicode.IsKhmerLetterOrMark(text[i]))
                {
                    i++;
                }

                string run = text.Substring(start, i - start);
                SegmentKhmerRun(run, start, results);
                continue;
            }

            // Khmer or Arabic number run
            if (KhmerUnicode.IsKhmerDigit(c) || char.IsDigit(c))
            {
                int start = i;
                while (i < text.Length && (KhmerUnicode.IsKhmerDigit(text[i]) || char.IsDigit(text[i]) || text[i] == ',' || text[i] == '.'))
                {
                    i++;
                }
                string token = text.Substring(start, i - start);
                results.Add(new WordSpan(token, token, start, token.Length, IsKhmer: false, IsKnownWord: true));
                continue;
            }

            // Latin / ASCII word run
            if (char.IsLetter(c))
            {
                int start = i;
                while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '\'' || text[i] == '-'))
                {
                    i++;
                }
                string token = text.Substring(start, i - start);
                results.Add(new WordSpan(token, token, start, token.Length, IsKhmer: false, IsKnownWord: true));
                continue;
            }

            // Punctuation / symbols
            string punct = text.Substring(i, 1);
            results.Add(new WordSpan(punct, punct, i, 1, IsKhmer: false, IsKnownWord: true));
            i++;
        }

        return results;
    }

    /// <summary>
    /// Simple list of segmented Khmer & non-Khmer tokens.
    /// </summary>
    public List<string> Segment(string text)
    {
        var spans = SegmentWithSpans(text);
        var tokens = new List<string>(spans.Count);
        foreach (var s in spans)
        {
            tokens.Add(s.Text);
        }
        return tokens;
    }

    /// <summary>
    /// Returns the active Khmer word fragment immediately before the caret and the preceding context word (for bigram ranking).
    /// </summary>
    public (WordSpan? CurrentWord, string? PreviousWord) GetCurrentWordBeforeCursor(string textBeforeCursor)
    {
        if (string.IsNullOrEmpty(textBeforeCursor))
        {
            return (null, null);
        }

        // If cursor is right after whitespace/punctuation, there is no active partial word
        char lastChar = textBeforeCursor[^1];
        if (!KhmerUnicode.IsKhmerLetterOrMark(lastChar))
        {
            return (null, null);
        }

        var spans = SegmentWithSpans(textBeforeCursor);
        if (spans.Count == 0)
        {
            return (null, null);
        }

        WordSpan current = spans[^1];
        if (!current.IsKhmer || current.EndIndex != textBeforeCursor.Length)
        {
            return (null, null);
        }

        string? prev = null;
        for (int idx = spans.Count - 2; idx >= 0; idx--)
        {
            if (spans[idx].IsKhmer)
            {
                prev = spans[idx].Normalized;
                break;
            }
        }

        return (current, prev);
    }

    /// <summary>
    /// Inserts invisible Zero-Width Space (\u200B) at Khmer word boundaries so Microsoft Word
    /// wraps Khmer lines cleanly without splitting words mid-syllable.
    /// </summary>
    public string InsertWordBreakZwsp(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        // First strip broken stray ZWSP inside Khmer runs, then re-insert at true word boundaries
        string cleaned = CleanZwsp(text);
        var sb = new StringBuilder(cleaned.Length + 64);

        int i = 0;
        while (i < cleaned.Length)
        {
            if (KhmerUnicode.IsKhmerLetterOrMark(cleaned[i]))
            {
                int start = i;
                while (i < cleaned.Length && KhmerUnicode.IsKhmerLetterOrMark(cleaned[i]))
                {
                    i++;
                }

                string run = cleaned.Substring(start, i - start);
                var runSpans = new List<WordSpan>();
                SegmentKhmerRun(run, start, runSpans);

                for (int k = 0; k < runSpans.Count; k++)
                {
                    if (k > 0)
                    {
                        sb.Append(KhmerUnicode.Zwsp);
                    }
                    sb.Append(runSpans[k].Text);
                }
            }
            else
            {
                sb.Append(cleaned[i]);
                i++;
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Removes all ZWSP (\u200B) characters from Khmer text (useful to undo or clean broken line breaks).
    /// </summary>
    public static string CleanZwsp(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            if (c != KhmerUnicode.Zwsp)
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    private void SegmentKhmerRun(string run, int baseOffset, List<WordSpan> output)
    {
        var clusters = KhmerGraphemeCluster.Split(run);
        int n = clusters.Count;
        if (n == 0)
        {
            return;
        }

        // Viterbi DP over grapheme clusters: maximize log-probability score
        var bestScore = new double[n + 1];
        var backPtr = new int[n + 1];
        var matchedWord = new bool[n + 1];
        var prevNormalized = new string?[n + 1];

        for (int idx = 1; idx <= n; idx++)
        {
            bestScore[idx] = double.NegativeInfinity;
            backPtr[idx] = idx - 1;
        }
        bestScore[0] = 0.0;

        for (int startCluster = 0; startCluster < n; startCluster++)
        {
            if (double.IsNegativeInfinity(bestScore[startCluster]))
            {
                continue;
            }

            int maxEnd = Math.Min(n, startCluster + MaxWordClusters);
            bool foundAnyKnown = false;

            for (int endCluster = startCluster + 1; endCluster <= maxEnd; endCluster++)
            {
                int charStart = clusters[startCluster].StartIndex;
                int charEnd = clusters[endCluster - 1].EndIndex;
                string rawSlice = run.Substring(charStart, charEnd - charStart);
                string normSlice = KhmerNormalizer.NormalizeForLookup(rawSlice);

                if (_repository.TryGetEntry(normSlice, out var entry))
                {
                    foundAnyKnown = true;
                    // Proper negative log-probability Viterbi scoring: fewer, longer known words naturally beat splitting
                    double unigramScore = Math.Log((Math.Max(entry.Frequency, 1) + 1.0) / 2_000_000.0);
                    double bigramBonus = 0.0;

                    if (_bigrams != null && prevNormalized[startCluster] is { Length: > 0 } prevWord)
                    {
                        bigramBonus = _bigrams.LogBonus(prevWord, normSlice) * 0.4;
                    }

                    double candidateScore = bestScore[startCluster] + unigramScore + bigramBonus;
                    if (candidateScore > bestScore[endCluster])
                    {
                        bestScore[endCluster] = candidateScore;
                        backPtr[endCluster] = startCluster;
                        matchedWord[endCluster] = true;
                        prevNormalized[endCluster] = normSlice;
                    }
                }
            }

            // Unknown-word (OOV) fallback: allow advancing by 1 cluster with strong negative log penalty
            int nextCluster = startCluster + 1;
            double oovPenalty = foundAnyKnown ? -14.5 : -11.5;
            double fallbackScore = bestScore[startCluster] + oovPenalty;
            if (fallbackScore > bestScore[nextCluster])
            {
                bestScore[nextCluster] = fallbackScore;
                backPtr[nextCluster] = startCluster;
                matchedWord[nextCluster] = false;
                prevNormalized[nextCluster] = null;
            }
        }

        // Backtrack cluster boundaries
        var rawSegments = new List<(int StartCluster, int EndCluster, bool Known)>();
        int cur = n;
        while (cur > 0)
        {
            int prev = backPtr[cur];
            rawSegments.Add((prev, cur, matchedWord[cur]));
            cur = prev;
        }
        rawSegments.Reverse();

        // Unknown-word (OOV) recovery: coalesce adjacent unknown 1-cluster segments into a single OOV word
        // so an unknown proper noun or misspelled word is reported as one token instead of scattered letters.
        int segIdx = 0;
        while (segIdx < rawSegments.Count)
        {
            var seg = rawSegments[segIdx];
            if (seg.Known)
            {
                EmitSpan(run, baseOffset, clusters, seg.StartCluster, seg.EndCluster, isKnown: true, output);
                segIdx++;
            }
            else
            {
                int oovStart = seg.StartCluster;
                int oovEnd = seg.EndCluster;
                segIdx++;
                while (segIdx < rawSegments.Count && !rawSegments[segIdx].Known)
                {
                    oovEnd = rawSegments[segIdx].EndCluster;
                    segIdx++;
                }

                EmitSpan(run, baseOffset, clusters, oovStart, oovEnd, isKnown: false, output);
            }
        }
    }

    private void EmitSpan(
        string run,
        int baseOffset,
        List<KhmerCluster> clusters,
        int startCluster,
        int endCluster,
        bool isKnown,
        List<WordSpan> output)
    {
        int charStart = clusters[startCluster].StartIndex;
        int charEnd = clusters[endCluster - 1].EndIndex;
        string slice = run.Substring(charStart, charEnd - charStart);
        string norm = KhmerNormalizer.NormalizeForLookup(slice);
        bool known = isKnown || _repository.Contains(norm);
        output.Add(new WordSpan(slice, norm, baseOffset + charStart, slice.Length, IsKhmer: true, IsKnownWord: known));
    }
}
