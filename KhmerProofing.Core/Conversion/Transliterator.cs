using KhmerProofing.Core.Dictionary;

namespace KhmerProofing.Core.Conversion;

/// <summary>
/// KhmerOS romanized-to-Khmer transliterator supporting custom TSV tables plus a built-in seed table,
/// ranked with AdaptiveDictionary preferences.
/// </summary>
public sealed class Transliterator
{
    private readonly Dictionary<string, List<(string Khmer, int Priority)>> _table = new(StringComparer.OrdinalIgnoreCase);
    private readonly AdaptiveDictionary? _adaptive;

    public Transliterator(AdaptiveDictionary? adaptive = null)
    {
        _adaptive = adaptive;
        LoadBuiltInSeed();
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
                int priority = parts.Length >= 3 && int.TryParse(parts[2], out int p) ? p : 100;
                AddEntry(parts[0].Trim(), parts[1].Trim(), priority);
            }
        }
    }

    public void AddEntry(string romanized, string khmer, int priority = 100)
    {
        if (string.IsNullOrWhiteSpace(romanized) || string.IsNullOrWhiteSpace(khmer)) return;
        string key = romanized.ToLowerInvariant();
        if (!_table.TryGetValue(key, out var list))
        {
            list = new List<(string, int)>();
            _table[key] = list;
        }
        list.RemoveAll(x => x.Khmer == khmer);
        list.Add((khmer, priority));
    }

    public List<string> Transliterate(string romanized, int max = 7)
    {
        if (string.IsNullOrWhiteSpace(romanized)) return new List<string>();
        string key = romanized.Trim().ToLowerInvariant();

        var scored = new Dictionary<string, double>(StringComparer.Ordinal);

        if (_table.TryGetValue(key, out var exact))
        {
            foreach (var (kh, prio) in exact)
            {
                double boost = _adaptive?.GetRankingBoost(kh) ?? 1.0;
                scored[kh] = (prio + 500) * boost;
            }
        }

        // Prefix matches for live typing
        foreach (var kv in _table)
        {
            if (kv.Key.StartsWith(key, StringComparison.OrdinalIgnoreCase) && kv.Key != key)
            {
                foreach (var (kh, prio) in kv.Value)
                {
                    double boost = _adaptive?.GetRankingBoost(kh) ?? 1.0;
                    double s = prio * boost;
                    if (!scored.TryGetValue(kh, out double cur) || s > cur)
                    {
                        scored[kh] = s;
                    }
                }
            }
        }

        return scored
            .OrderByDescending(kv => kv.Value)
            .Take(max)
            .Select(kv => kv.Key)
            .ToList();
    }

    private void LoadBuiltInSeed()
    {
        (string Rom, string Kh, int Prio)[] seed =
        [
            ("soksabay", "សុខសប្បាយ", 500),
            ("suosdey", "សួស្តី", 500),
            ("chomreabsour", "ជម្រាបសួរ", 480),
            ("orkun", "អរគុណ", 500),
            ("somorkun", "សូមអរគុណ", 490),
            ("somtos", "សូមទោស", 470),
            ("khnhom", "ខ្ញុំ", 500),
            ("knyom", "ខ្ញុំ", 480),
            ("neak", "អ្នក", 470),
            ("yeung", "យើង", 470),
            ("kampuchea", "កម្ពុជា", 500),
            ("cambodia", "កម្ពុជា", 450),
            ("phnompenh", "ភ្នំពេញ", 500),
            ("khmer", "ខ្មែរ", 500),
            ("pheasa", "ភាសា", 460),
            ("pheasakhmer", "ភាសាខ្មែរ", 490),
            ("korkor", "កកូរ", 480),
            ("koko", "កកូរ", 440),
            ("bat", "បាទ", 460),
            ("chas", "ចាស", 460),
            ("te", "ទេ", 450),
            ("mean", "មាន", 470),
            ("min", "មិន", 470),
            ("ban", "បាន", 470),
            ("neng", "និង", 460),
            ("ning", "នឹង", 460),
            ("ekasa", "ឯកសារ", 450),
            ("vachananukrom", "វចនានុក្រម", 460),
            ("akkaraviroth", "អក្ខរាវិរុទ្ធ", 460),
            ("tngai", "ថ្ងៃ", 460),
            ("khai", "ខែ", 450),
            ("chnam", "ឆ្នាំ", 450)
        ];

        foreach (var (r, k, p) in seed) AddEntry(r, k, p);
    }
}
