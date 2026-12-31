using KhmerProofing.Core.Normalization;

namespace KhmerProofing.Core.Proofing;

/// <summary>
/// Khmer-aware weighted Damerau-Levenshtein edit distance operating on Khmer grapheme clusters
/// (and fine-grained within-cluster confusions like ្ត ↔ ្ដ, ន ↔ ណ, ិ ↔ ី, ុ ↔ ូ).
/// </summary>
public static class KhmerConfusionMatrix
{
    private static readonly Dictionary<(char, char), double> CharSubstitutionCosts = BuildCharCosts();

    public static double WeightedDistance(string source, string target)
    {
        if (string.Equals(source, target, StringComparison.Ordinal)) return 0.0;
        if (string.IsNullOrEmpty(source)) return KhmerGraphemeCluster.Split(target).Count;
        if (string.IsNullOrEmpty(target)) return KhmerGraphemeCluster.Split(source).Count;

        var a = KhmerGraphemeCluster.SplitStrings(source);
        var b = KhmerGraphemeCluster.SplitStrings(target);
        int n = a.Count;
        int m = b.Count;

        var dp = new double[n + 1, m + 1];
        for (int i = 0; i <= n; i++) dp[i, 0] = i;
        for (int j = 0; j <= m; j++) dp[0, j] = j;

        for (int i = 1; i <= n; i++)
        {
            for (int j = 1; j <= m; j++)
            {
                double subCost = ClusterSubstitutionCost(a[i - 1], b[j - 1]);
                double best = Math.Min(
                    Math.Min(dp[i - 1, j] + 1.0, dp[i, j - 1] + 1.0),
                    dp[i - 1, j - 1] + subCost);

                // Adjacent cluster transposition (common fast-typing swap)
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                {
                    best = Math.Min(best, dp[i - 2, j - 2] + 0.65);
                }

                dp[i, j] = best;
            }
        }

        return dp[n, m];
    }

    private static double ClusterSubstitutionCost(string c1, string c2)
    {
        if (string.Equals(c1, c2, StringComparison.Ordinal)) return 0.0;

        // Visually identical Coeng Ta (្ត) vs Coeng Da (្ដ) — #1 real-world Khmer typo!
        if (c1.Replace("្ត", "្ដ") == c2.Replace("្ត", "្ដ"))
        {
            return 0.15;
        }

        // Compute fine-grained character-level weighted edit distance inside the cluster, normalized to [0.15, 1.0]
        int n = c1.Length;
        int m = c2.Length;
        var dp = new double[n + 1, m + 1];
        for (int i = 0; i <= n; i++) dp[i, 0] = i * 0.45;
        for (int j = 0; j <= m; j++) dp[0, j] = j * 0.45;

        for (int i = 1; i <= n; i++)
        {
            for (int j = 1; j <= m; j++)
            {
                double cost = CharCost(c1[i - 1], c2[j - 1]);
                dp[i, j] = Math.Min(
                    Math.Min(dp[i - 1, j] + 0.45, dp[i, j - 1] + 0.45),
                    dp[i - 1, j - 1] + cost);
            }
        }

        return Math.Min(1.0, dp[n, m]);
    }

    private static double CharCost(char a, char b)
    {
        if (a == b) return 0.0;
        if (CharSubstitutionCosts.TryGetValue((a, b), out double cost)) return cost;
        return 0.85;
    }

    private static Dictionary<(char, char), double> BuildCharCosts()
    {
        var map = new Dictionary<(char, char), double>();

        void AddPair(char x, char y, double cost)
        {
            map[(x, y)] = cost;
            map[(y, x)] = cost;
        }

        // Visually/phonetically confusable Khmer consonants
        AddPair('ត', 'ដ', 0.15); // Coeng Ta vs Coeng Da
        AddPair('ន', 'ណ', 0.25);
        AddPair('ស', 'ឝ', 0.20);
        AddPair('ស', 'ឞ', 0.20);
        AddPair('ឝ', 'ឞ', 0.20);
        AddPair('ក', 'គ', 0.35);
        AddPair('ខ', 'ឃ', 0.35);
        AddPair('ច', 'ជ', 0.35);
        AddPair('ឆ', 'ឈ', 0.35);
        AddPair('ត', 'ទ', 0.35);
        AddPair('ថ', 'ធ', 0.35);
        AddPair('ប', 'ព', 0.35);
        AddPair('ផ', 'ភ', 0.35);
        AddPair('ញ', 'ហ', 0.30); // បញ្ហា vs បញ្ញា
        AddPair('ល', 'ឡ', 0.25);
        AddPair('ដ', 'ឋ', 0.35);
        AddPair('ត', 'ថ', 0.35);
        AddPair('ទ', 'ធ', 0.35);

        // Vowels & diacritics
        AddPair('ិ', 'ី', 0.25);
        AddPair('ឹ', 'ឺ', 0.25);
        AddPair('ុ', 'ូ', 0.25);
        AddPair('េ', 'ែ', 0.30);
        AddPair('ែ', 'ៃ', 0.35);
        AddPair('ោ', 'ៅ', 0.30);
        AddPair('ៀ', 'ឿ', 0.25);
        AddPair('៉', '៊', 0.20);
        AddPair('់', '័', 0.25);
        AddPair('់', '៍', 0.30);
        AddPair('័', '៍', 0.30);

        return map;
    }
}
