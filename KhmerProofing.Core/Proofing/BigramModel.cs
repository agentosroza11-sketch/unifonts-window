using KhmerProofing.Core.Normalization;

namespace KhmerProofing.Core.Proofing;

/// <summary>
/// Context-aware Khmer bigram language model for Viterbi segmentation and suggestion ranking.
/// </summary>
public sealed class BigramModel
{
    private readonly Dictionary<string, Dictionary<string, int>> _counts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _totals = new(StringComparer.Ordinal);

    public int PairCount { get; private set; }

    public void Add(string previousWord, string nextWord, int count = 1)
    {
        string prev = KhmerNormalizer.NormalizeForLookup(previousWord);
        string next = KhmerNormalizer.NormalizeForLookup(nextWord);
        if (string.IsNullOrEmpty(prev) || string.IsNullOrEmpty(next) || count <= 0) return;

        if (!_counts.TryGetValue(prev, out var nextMap))
        {
            nextMap = new Dictionary<string, int>(StringComparer.Ordinal);
            _counts[prev] = nextMap;
        }

        if (!nextMap.ContainsKey(next)) PairCount++;
        nextMap[next] = nextMap.TryGetValue(next, out int cur) ? cur + count : count;
        _totals[prev] = _totals.TryGetValue(prev, out int tot) ? tot + count : count;
    }

    public double Probability(string? previousWord, string candidate)
    {
        if (string.IsNullOrEmpty(previousWord) || string.IsNullOrEmpty(candidate))
        {
            return 0.0;
        }

        string prev = KhmerNormalizer.NormalizeForLookup(previousWord);
        string next = KhmerNormalizer.NormalizeForLookup(candidate);

        if (_counts.TryGetValue(prev, out var nextMap)
            && nextMap.TryGetValue(next, out int c)
            && _totals.TryGetValue(prev, out int tot)
            && tot > 0)
        {
            return (double)c / tot;
        }
        return 0.0;
    }

    public double LogBonus(string? previousWord, string candidate)
    {
        double p = Probability(previousWord, candidate);
        return p > 0.0 ? Math.Log(1.0 + p * 12.0) : 0.0;
    }

    public void LoadFromTsv(string path)
    {
        if (!File.Exists(path)) return;
        foreach (string raw in File.ReadLines(path))
        {
            if (string.IsNullOrWhiteSpace(raw) || raw.StartsWith('#')) continue;
            string[] parts = raw.Split('\t');
            if (parts.Length >= 2)
            {
                int count = parts.Length >= 3 && int.TryParse(parts[2], out int c) ? c : 10;
                Add(parts[0], parts[1], count);
            }
        }
    }

    public static BigramModel CreateBuiltInSeed()
    {
        var model = new BigramModel();
        (string Prev, string Next, int Count)[] pairs =
        [
            ("ខ្ញុំ", "ស្រឡាញ់", 80),
            ("ខ្ញុំ", "ចង់", 90),
            ("ខ្ញុំ", "មាន", 95),
            ("ខ្ញុំ", "ធ្វើការ", 75),
            ("ខ្ញុំ", "រៀន", 70),
            ("ប្រទេស", "កម្ពុជា", 250),
            ("ភាសា", "ខ្មែរ", 300),
            ("រាជធានី", "ភ្នំពេញ", 240),
            ("សូម", "អរគុណ", 200),
            ("សូម", "ជម្រាបសួរ", 140),
            ("ពិនិត្យ", "អក្ខរាវិរុទ្ធ", 180),
            ("អក្ខរាវិរុទ្ធ", "ភាសាខ្មែរ", 160),
            ("ពុម្ពអក្សរ", "ខ្មែរ", 150),
            ("ថ្ងៃ", "នេះ", 120),
            ("មិន", "អាច", 140),
            ("មិន", "បាន", 150),
            ("មិន", "មាន", 160),
            ("មិន", "ត្រូវ", 130),
            ("ត្រូវ", "បាន", 160),
            ("ជា", "ភាសាខ្មែរ", 130),
            ("ក្នុង", "ប្រទេស", 140),
            ("ក្នុង", "ឯកសារ", 120),
            ("នៅ", "ក្នុង", 200),
            ("នៅ", "ភ្នំពេញ", 130),
            ("នៅ", "កម្ពុជា", 140),
            ("អ្នក", "ប្រើប្រាស់", 180),
            ("អ្នក", "សរសេរ", 90),
            ("ជាតិ", "សាសនា", 220),
            ("សាសនា", "ព្រះមហាក្សត្រ", 220),
            ("ត្រូវនឹង", "ថ្ងៃ", 140)
        ];

        foreach (var (p, n, c) in pairs)
        {
            model.Add(p, n, c);
        }
        return model;
    }
}
