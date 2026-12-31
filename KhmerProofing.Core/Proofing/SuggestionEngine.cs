using KhmerProofing.Core.Dictionary;
using KhmerProofing.Core.Normalization;

namespace KhmerProofing.Core.Proofing;

public sealed record SuggestionItem(
    string Word,
    double Score,
    string SourceTag,
    string Definition = "");

/// <summary>
/// Unified Khmer suggestion engine combining prefix autocomplete, SymSpell + Khmer confusion-matrix
/// typo correction, bigram context ranking, and user adaptive frequency learning.
/// </summary>
public sealed class SuggestionEngine
{
    private readonly DictionaryRepository _repository;
    private readonly BigramModel? _bigrams;
    private readonly AdaptiveDictionary? _adaptive;

    public SuggestionEngine(
        DictionaryRepository repository,
        BigramModel? bigrams = null,
        AdaptiveDictionary? adaptive = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _bigrams = bigrams;
        _adaptive = adaptive;
    }

    /// <summary>
    /// Suggests ranked completions for live typing (prefix matches + typo corrections if prefix has few hits).
    /// </summary>
    public List<SuggestionItem> SuggestForTyping(string partialWord, string? previousWord = null, int max = 7)
    {
        string norm = KhmerNormalizer.NormalizeForLookup(partialWord);
        if (string.IsNullOrEmpty(norm)) return new List<SuggestionItem>();

        var scored = new Dictionary<string, SuggestionItem>(StringComparer.Ordinal);

        // 1. Fast prefix matches
        var prefixMatches = _repository.FindByPrefix(norm, max * 3);
        foreach (var entry in prefixMatches)
        {
            double score = ComputeCombinedScore(
                entry,
                baseScore: entry.NormalizedWord == norm ? 1.5 : 1.25,
                previousWord);
            AddBest(scored, new SuggestionItem(entry.Word, score, "prefix", entry.Definition));
        }

        // 2. If user typed a misspelling (e.g., ស្ដ្រី instead of ស្ត្រី) or few prefix hits, add SymSpell typo fixes
        if (scored.Count < max)
        {
            foreach (var spellItem in SuggestSpellingCorrections(norm, previousWord, max))
            {
                AddBest(scored, spellItem);
            }
        }

        return scored.Values
            .OrderByDescending(s => s.Score)
            .ThenBy(s => s.Word.Length)
            .Take(max)
            .ToList();
    }

    /// <summary>
    /// Suggests ranked spelling corrections for an unknown or misspelled Khmer word using
    /// SymSpell candidate generation + Khmer confusion-matrix weighted edit distance.
    /// </summary>
    public List<SuggestionItem> SuggestSpellingCorrections(string misspelledWord, string? previousWord = null, int max = 7)
    {
        string norm = KhmerNormalizer.NormalizeForLookup(misspelledWord);
        if (string.IsNullOrEmpty(norm)) return new List<SuggestionItem>();

        var snap = _repository.GetSnapshot();
        var candidates = snap.SymSpell.GetCandidates(norm);
        var scored = new List<SuggestionItem>();

        foreach (string candNorm in candidates)
        {
            if (candNorm == norm) continue;
            if (!snap.Entries.TryGetValue(candNorm, out var entry)) continue;

            double dist = KhmerConfusionMatrix.WeightedDistance(norm, candNorm);
            if (dist > 2.2) continue;

            // Lower edit distance = dramatically higher score
            double similarity = 1.0 / (0.25 + dist * 1.4);
            double score = ComputeCombinedScore(entry, similarity, previousWord);
            scored.Add(new SuggestionItem(entry.Word, score, "spell", entry.Definition));
        }

        return scored
            .OrderByDescending(s => s.Score)
            .ThenBy(s => s.Word.Length)
            .Take(max)
            .ToList();
    }

    private double ComputeCombinedScore(DictEntry entry, double baseScore, string? previousWord)
    {
        double freqWeight = 1.0 + Math.Log10(Math.Max(entry.Frequency, 1) + 10.0) * 0.35;
        double bigramBoost = _bigrams != null ? 1.0 + _bigrams.Probability(previousWord, entry.NormalizedWord) * 2.5 : 1.0;
        double adaptiveBoost = _adaptive?.GetRankingBoost(entry.NormalizedWord) ?? 1.0;
        double sourceBoost = entry.Source == DictEntrySource.Base ? 1.0 : 1.15;

        return baseScore * freqWeight * bigramBoost * adaptiveBoost * sourceBoost;
    }

    private static void AddBest(Dictionary<string, SuggestionItem> map, SuggestionItem item)
    {
        if (!map.TryGetValue(item.Word, out var existing) || item.Score > existing.Score)
        {
            map[item.Word] = item;
        }
    }
}
