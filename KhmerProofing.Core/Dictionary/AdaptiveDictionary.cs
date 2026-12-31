using System.Text.Json;
using KhmerProofing.Core.Normalization;

namespace KhmerProofing.Core.Dictionary;

public sealed class AdaptiveWordStats
{
    public int AcceptedCount { get; set; }
    public int IgnoredCount { get; set; }
    public DateTimeOffset LastUsedUtc { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Tracks user acceptance and ignore counts to personalize Khmer autocomplete & spelling suggestion ranking.
/// Stored as OneDrive-safe JSON in %LOCALAPPDATA%\Unifonts\KhmerProofing\.
/// </summary>
public sealed class AdaptiveDictionary
{
    private readonly object _gate = new();
    private readonly Dictionary<string, AdaptiveWordStats> _stats = new(StringComparer.Ordinal);
    private readonly string? _storagePath;

    public AdaptiveDictionary(string? storagePath = null)
    {
        _storagePath = storagePath;
        Load();
    }

    public void RecordAccepted(string word)
    {
        string norm = KhmerNormalizer.NormalizeForLookup(word);
        if (string.IsNullOrEmpty(norm)) return;

        lock (_gate)
        {
            if (!_stats.TryGetValue(norm, out var s))
            {
                s = new AdaptiveWordStats();
                _stats[norm] = s;
            }
            s.AcceptedCount++;
            s.LastUsedUtc = DateTimeOffset.UtcNow;
        }
        Save();
    }

    public void RecordIgnored(string word)
    {
        string norm = KhmerNormalizer.NormalizeForLookup(word);
        if (string.IsNullOrEmpty(norm)) return;

        lock (_gate)
        {
            if (!_stats.TryGetValue(norm, out var s))
            {
                s = new AdaptiveWordStats();
                _stats[norm] = s;
            }
            s.IgnoredCount++;
            s.LastUsedUtc = DateTimeOffset.UtcNow;
        }
        Save();
    }

    public AdaptiveWordStats? GetStats(string word)
    {
        string norm = KhmerNormalizer.NormalizeForLookup(word);
        lock (_gate)
        {
            return _stats.TryGetValue(norm, out var s) ? s : null;
        }
    }

    /// <summary>
    /// Multiplicative ranking boost based on user history (1.0 = neutral, up to 3.0x for frequently accepted words).
    /// </summary>
    public double GetRankingBoost(string normalizedWord)
    {
        lock (_gate)
        {
            if (!_stats.TryGetValue(normalizedWord, out var s))
            {
                return 1.0;
            }

            double boost = 1.0 + Math.Min(2.0, Math.Log(s.AcceptedCount + 1.0) * 0.65);
            if (s.IgnoredCount > s.AcceptedCount + 2)
            {
                boost *= 0.85;
            }
            return boost;
        }
    }

    public void Reset()
    {
        lock (_gate)
        {
            _stats.Clear();
        }
        Save();
    }

    private void Load()
    {
        if (string.IsNullOrEmpty(_storagePath) || !File.Exists(_storagePath)) return;
        try
        {
            string json = File.ReadAllText(_storagePath);
            var loaded = JsonSerializer.Deserialize<Dictionary<string, AdaptiveWordStats>>(json);
            if (loaded != null)
            {
                lock (_gate)
                {
                    foreach (var kv in loaded)
                    {
                        _stats[kv.Key] = kv.Value;
                    }
                }
            }
        }
        catch
        {
            // Resilient against corrupt local cache
        }
    }

    private void Save()
    {
        if (string.IsNullOrEmpty(_storagePath)) return;
        try
        {
            string? dir = Path.GetDirectoryName(_storagePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            string json;
            lock (_gate)
            {
                json = JsonSerializer.Serialize(_stats, new JsonSerializerOptions { WriteIndented = true });
            }

            string tmp = _storagePath + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, _storagePath, overwrite: true);
        }
        catch
        {
            // Best-effort persistence
        }
    }
}
