using KhmerProofing.Core.Normalization;

namespace KhmerProofing.Core.Proofing;

/// <summary>
/// Symmetric Delete (SymSpell) index operating on Khmer grapheme clusters plus Coeng Ta/Da folding
/// for sub-millisecond candidate generation on 44k+ word dictionaries.
/// </summary>
public sealed class SymSpellIndex
{
    private readonly int _maxEditDistance;
    private readonly Dictionary<string, List<string>> _deletes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _foldedBuckets = new(StringComparer.Ordinal);

    public SymSpellIndex(int maxEditDistance = 2)
    {
        _maxEditDistance = Math.Clamp(maxEditDistance, 1, 2);
    }

    public void Build(IEnumerable<string> normalizedWords)
    {
        _deletes.Clear();
        _foldedBuckets.Clear();

        foreach (string word in normalizedWords)
        {
            if (string.IsNullOrEmpty(word)) continue;

            // Fold visually identical ្ត/្ដ for instant O(1) recall
            string folded = FoldConfusables(word);
            AddToBucket(_foldedBuckets, folded, word);

            var clusters = KhmerGraphemeCluster.SplitStrings(word);
            if (clusters.Count == 0) continue;

            var generated = new HashSet<string>(StringComparer.Ordinal);
            GenerateClusterDeletes(clusters, _maxEditDistance, generated);
            foreach (string del in generated)
            {
                AddToBucket(_deletes, del, word);
            }
        }
    }

    public HashSet<string> GetCandidates(string normalizedInput)
    {
        var candidates = new HashSet<string>(StringComparer.Ordinal);
        if (string.IsNullOrEmpty(normalizedInput)) return candidates;

        string folded = FoldConfusables(normalizedInput);
        if (_foldedBuckets.TryGetValue(folded, out var foldedMatches))
        {
            foreach (string w in foldedMatches) candidates.Add(w);
        }

        if (_deletes.TryGetValue(normalizedInput, out var direct))
        {
            foreach (string w in direct) candidates.Add(w);
        }

        var clusters = KhmerGraphemeCluster.SplitStrings(normalizedInput);
        if (clusters.Count > 0)
        {
            var deletes = new HashSet<string>(StringComparer.Ordinal);
            GenerateClusterDeletes(clusters, _maxEditDistance, deletes);
            foreach (string del in deletes)
            {
                if (_deletes.TryGetValue(del, out var list))
                {
                    foreach (string w in list) candidates.Add(w);
                }
            }
        }

        return candidates;
    }

    private static string FoldConfusables(string word) =>
        word.Replace("្ត", "្ដ")
            .Replace('ឝ', 'ស')
            .Replace('ឞ', 'ស')
            .Replace('ណ', 'ន');

    private const int PrefixClusterLimit = 7;

    private static void GenerateClusterDeletes(List<string> clusters, int maxDepth, HashSet<string> output)
    {
        if (clusters.Count <= 1) return;

        // SymSpell prefix-length optimization: keeps 44k-word index build under ~250 ms & low RAM
        int limit = Math.Min(clusters.Count, PrefixClusterLimit);

        for (int i = 0; i < limit; i++)
        {
            string d1 = JoinPrefixExcept(clusters, limit, i, -1);
            output.Add(d1);

            if (maxDepth >= 2 && limit >= 3 && limit <= 6)
            {
                for (int j = i + 1; j < limit; j++)
                {
                    output.Add(JoinPrefixExcept(clusters, limit, i, j));
                }
            }
        }
    }

    private static string JoinPrefixExcept(List<string> clusters, int limit, int skip1, int skip2)
    {
        int len = 0;
        for (int i = 0; i < limit; i++)
        {
            if (i != skip1 && i != skip2) len += clusters[i].Length;
        }
        return string.Create(len, (clusters, limit, skip1, skip2), static (span, state) =>
        {
            int pos = 0;
            for (int i = 0; i < state.limit; i++)
            {
                if (i == state.skip1 || i == state.skip2) continue;
                string c = state.clusters[i];
                c.AsSpan().CopyTo(span.Slice(pos, c.Length));
                pos += c.Length;
            }
        });
    }

    private static void AddToBucket(Dictionary<string, List<string>> map, string key, string word)
    {
        if (!map.TryGetValue(key, out var list))
        {
            list = new List<string>(2);
            map[key] = list;
        }
        if (list.Count < 64 && !list.Contains(word))
        {
            list.Add(word);
        }
    }
}
