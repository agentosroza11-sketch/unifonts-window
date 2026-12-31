using System.Text.Json;
using KhmerProofing.Core.Normalization;
using KhmerProofing.Core.Proofing;

namespace KhmerProofing.Core.Dictionary;

public sealed class DictionaryStateSnapshot
{
    public Dictionary<string, DictEntry> Entries { get; }
    public List<string> SortedKeys { get; }
    public SymSpellIndex SymSpell { get; }

    public DictionaryStateSnapshot(
        Dictionary<string, DictEntry> entries,
        List<string> sortedKeys,
        SymSpellIndex symSpell)
    {
        Entries = entries;
        SortedKeys = sortedKeys;
        SymSpell = symSpell;
    }
}

internal sealed class UserOverlayData
{
    public List<DictEntry> UserEntries { get; set; } = new();
    public HashSet<string> DeletedWords { get; set; } = new(StringComparer.Ordinal);
    public HashSet<string> GlobalIgnoredWords { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<string, HashSet<string>> DocumentIgnoredWords { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, List<DictEntry>> DocumentEntries { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// Thread-safe, lock-free-reading repository merging read-only base dictionary, user overrides,
/// soft-deletes, per-document custom words, and global/document ignore lists.
/// </summary>
public sealed class DictionaryRepository
{
    private readonly object _writeGate = new();
    private readonly Dictionary<string, DictEntry> _baseEntries = new(StringComparer.Ordinal);
    private readonly UserOverlayData _overlay = new();
    private readonly string? _overlayPath;
    private string? _activeDocumentId;

    private volatile DictionaryStateSnapshot _snapshot;

    public event EventHandler? DictionaryChanged;

    public int Count => _snapshot.Entries.Count;
    public string? ActiveDocumentId => _activeDocumentId;

    public DictionaryRepository(string? overlayPath = null)
    {
        _overlayPath = overlayPath;
        _snapshot = new DictionaryStateSnapshot(
            new Dictionary<string, DictEntry>(StringComparer.Ordinal),
            new List<string>(),
            new SymSpellIndex());
        LoadOverlay();
    }

    public static DictionaryRepository CreateWithBuiltInSeed(string? overlayPath = null)
    {
        var repo = new DictionaryRepository(overlayPath);
        repo.LoadBaseEntries(KhmerDictionaryLoader.CreateBuiltInSeedEntries());
        return repo;
    }

    public void LoadBaseEntries(IEnumerable<DictEntry> entries)
    {
        lock (_writeGate)
        {
            _baseEntries.Clear();
            foreach (var entry in entries)
            {
                if (string.IsNullOrEmpty(entry.NormalizedWord)) continue;
                if (!_baseEntries.TryGetValue(entry.NormalizedWord, out var existing)
                    || entry.Frequency > existing.Frequency)
                {
                    _baseEntries[entry.NormalizedWord] = entry;
                }
            }
            RebuildSnapshotLocked();
        }
        DictionaryChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ImportCsvIntoUserDictionary(string csvPath)
    {
        var imported = KhmerDictionaryLoader.LoadFromFile(csvPath, DictEntrySource.User);
        lock (_writeGate)
        {
            var existingMap = _overlay.UserEntries.ToDictionary(e => e.NormalizedWord, StringComparer.Ordinal);
            foreach (var item in imported)
            {
                _overlay.DeletedWords.Remove(item.NormalizedWord);
                existingMap[item.NormalizedWord] = item with { Source = DictEntrySource.User, ModifiedAtUtc = DateTimeOffset.UtcNow };
            }
            _overlay.UserEntries = existingMap.Values.ToList();
            SaveOverlayLocked();
            RebuildSnapshotLocked();
        }
        DictionaryChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetActiveDocument(string? documentId)
    {
        lock (_writeGate)
        {
            if (string.Equals(_activeDocumentId, documentId, StringComparison.OrdinalIgnoreCase)) return;
            _activeDocumentId = documentId;
            RebuildSnapshotLocked();
        }
        DictionaryChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool Contains(string word)
    {
        string norm = KhmerNormalizer.NormalizeForLookup(word);
        return !string.IsNullOrEmpty(norm) && _snapshot.Entries.ContainsKey(norm);
    }

    public bool TryGetEntry(string normalizedWord, out DictEntry entry) =>
        _snapshot.Entries.TryGetValue(normalizedWord, out entry!);

    public bool IsIgnored(string word, string? documentId = null)
    {
        string norm = KhmerNormalizer.NormalizeForLookup(word);
        if (string.IsNullOrEmpty(norm)) return false;

        lock (_writeGate)
        {
            if (_overlay.GlobalIgnoredWords.Contains(norm)) return true;
            string? docKey = documentId ?? _activeDocumentId;
            if (!string.IsNullOrEmpty(docKey)
                && _overlay.DocumentIgnoredWords.TryGetValue(docKey, out var docSet)
                && docSet.Contains(norm))
            {
                return true;
            }
        }
        return false;
    }

    public void AddOrUpdateUserEntry(string word, string pos = "", string pronunciation = "", string definition = "", int frequency = 500)
    {
        string norm = KhmerNormalizer.NormalizeForLookup(word);
        if (string.IsNullOrEmpty(norm)) return;

        lock (_writeGate)
        {
            _overlay.DeletedWords.Remove(norm);
            _overlay.UserEntries.RemoveAll(e => e.NormalizedWord == norm);
            _overlay.UserEntries.Add(new DictEntry(
                word.Trim(), norm, pos.Trim(), pronunciation.Trim(), definition.Trim(),
                frequency, DictEntrySource.User, false, DateTimeOffset.UtcNow));
            SaveOverlayLocked();
            RebuildSnapshotLocked();
        }
        DictionaryChanged?.Invoke(this, EventArgs.Empty);
    }

    public void AddDocumentEntry(string word, string documentId, string definition = "")
    {
        string norm = KhmerNormalizer.NormalizeForLookup(word);
        if (string.IsNullOrEmpty(norm) || string.IsNullOrEmpty(documentId)) return;

        lock (_writeGate)
        {
            if (!_overlay.DocumentEntries.TryGetValue(documentId, out var list))
            {
                list = new List<DictEntry>();
                _overlay.DocumentEntries[documentId] = list;
            }
            list.RemoveAll(e => e.NormalizedWord == norm);
            list.Add(new DictEntry(word.Trim(), norm, "", "", definition.Trim(), 500, DictEntrySource.Document, false, DateTimeOffset.UtcNow));
            SaveOverlayLocked();
            RebuildSnapshotLocked();
        }
        DictionaryChanged?.Invoke(this, EventArgs.Empty);
    }

    public void DeleteWord(string word)
    {
        string norm = KhmerNormalizer.NormalizeForLookup(word);
        if (string.IsNullOrEmpty(norm)) return;

        lock (_writeGate)
        {
            _overlay.UserEntries.RemoveAll(e => e.NormalizedWord == norm);
            if (_baseEntries.ContainsKey(norm))
            {
                _overlay.DeletedWords.Add(norm);
            }
            SaveOverlayLocked();
            RebuildSnapshotLocked();
        }
        DictionaryChanged?.Invoke(this, EventArgs.Empty);
    }

    public void IgnoreWord(string word, string? documentId = null)
    {
        string norm = KhmerNormalizer.NormalizeForLookup(word);
        if (string.IsNullOrEmpty(norm)) return;

        lock (_writeGate)
        {
            if (string.IsNullOrEmpty(documentId))
            {
                _overlay.GlobalIgnoredWords.Add(norm);
            }
            else
            {
                if (!_overlay.DocumentIgnoredWords.TryGetValue(documentId, out var set))
                {
                    set = new HashSet<string>(StringComparer.Ordinal);
                    _overlay.DocumentIgnoredWords[documentId] = set;
                }
                set.Add(norm);
            }
            SaveOverlayLocked();
        }
        DictionaryChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ResetUserOverrides()
    {
        lock (_writeGate)
        {
            _overlay.UserEntries.Clear();
            _overlay.DeletedWords.Clear();
            _overlay.GlobalIgnoredWords.Clear();
            _overlay.DocumentIgnoredWords.Clear();
            _overlay.DocumentEntries.Clear();
            SaveOverlayLocked();
            RebuildSnapshotLocked();
        }
        DictionaryChanged?.Invoke(this, EventArgs.Empty);
    }

    public IReadOnlyList<DictEntry> GetAllEntries() =>
        _snapshot.Entries.Values.OrderBy(e => e.Word, StringComparer.Ordinal).ToList();

    public IReadOnlyList<DictEntry> Search(string query, int max = 500)
    {
        var snap = _snapshot;
        if (string.IsNullOrWhiteSpace(query))
        {
            return snap.Entries.Values.Take(max).ToList();
        }

        string q = query.Trim();
        string normQ = KhmerNormalizer.NormalizeForLookup(q);

        return snap.Entries.Values
            .Where(e =>
                e.NormalizedWord.Contains(normQ, StringComparison.Ordinal)
                || e.Word.Contains(q, StringComparison.OrdinalIgnoreCase)
                || e.Definition.Contains(q, StringComparison.OrdinalIgnoreCase)
                || e.Pos.Contains(q, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(e => e.NormalizedWord.StartsWith(normQ, StringComparison.Ordinal))
            .ThenByDescending(e => e.Frequency)
            .Take(max)
            .ToList();
    }

    /// <summary>
    /// Binary-search prefix lookup over sorted normalized keys (O(log N + k)).
    /// </summary>
    public List<DictEntry> FindByPrefix(string prefix, int max = 20)
    {
        string normPrefix = KhmerNormalizer.NormalizeForLookup(prefix);
        if (string.IsNullOrEmpty(normPrefix)) return new List<DictEntry>();

        var snap = _snapshot;
        var keys = snap.SortedKeys;
        int idx = keys.BinarySearch(normPrefix, StringComparer.Ordinal);
        if (idx < 0) idx = ~idx;

        var matches = new List<DictEntry>();
        while (idx < keys.Count && keys[idx].StartsWith(normPrefix, StringComparison.Ordinal))
        {
            if (snap.Entries.TryGetValue(keys[idx], out var entry))
            {
                matches.Add(entry);
            }
            idx++;
            if (matches.Count >= max * 4) break;
        }

        return matches
            .OrderByDescending(e => e.Frequency)
            .ThenBy(e => e.Word.Length)
            .Take(max)
            .ToList();
    }

    public DictionaryStateSnapshot GetSnapshot() => _snapshot;

    private void RebuildSnapshotLocked()
    {
        var merged = new Dictionary<string, DictEntry>(_baseEntries.Count + _overlay.UserEntries.Count, StringComparer.Ordinal);
        foreach (var kv in _baseEntries)
        {
            if (!_overlay.DeletedWords.Contains(kv.Key))
            {
                merged[kv.Key] = kv.Value;
            }
        }

        foreach (var userEntry in _overlay.UserEntries)
        {
            if (!string.IsNullOrEmpty(userEntry.NormalizedWord))
            {
                merged[userEntry.NormalizedWord] = userEntry;
            }
        }

        if (!string.IsNullOrEmpty(_activeDocumentId)
            && _overlay.DocumentEntries.TryGetValue(_activeDocumentId, out var docList))
        {
            foreach (var docEntry in docList)
            {
                if (!string.IsNullOrEmpty(docEntry.NormalizedWord))
                {
                    merged[docEntry.NormalizedWord] = docEntry;
                }
            }
        }

        var sortedKeys = merged.Keys.ToList();
        sortedKeys.Sort(StringComparer.Ordinal);

        var symSpell = new SymSpellIndex(maxEditDistance: 2);
        symSpell.Build(sortedKeys);

        _snapshot = new DictionaryStateSnapshot(merged, sortedKeys, symSpell);
    }

    private void LoadOverlay()
    {
        if (string.IsNullOrEmpty(_overlayPath) || !File.Exists(_overlayPath)) return;
        try
        {
            string json = File.ReadAllText(_overlayPath);
            var loaded = JsonSerializer.Deserialize<UserOverlayData>(json);
            if (loaded != null)
            {
                _overlay.UserEntries = loaded.UserEntries ?? new();
                _overlay.DeletedWords = loaded.DeletedWords ?? new(StringComparer.Ordinal);
                _overlay.GlobalIgnoredWords = loaded.GlobalIgnoredWords ?? new(StringComparer.Ordinal);
                _overlay.DocumentIgnoredWords = loaded.DocumentIgnoredWords ?? new(StringComparer.OrdinalIgnoreCase);
                _overlay.DocumentEntries = loaded.DocumentEntries ?? new(StringComparer.OrdinalIgnoreCase);
            }
        }
        catch
        {
            // Resilient against corrupted overlay file
        }
    }

    private void SaveOverlayLocked()
    {
        if (string.IsNullOrEmpty(_overlayPath)) return;
        try
        {
            string? dir = Path.GetDirectoryName(_overlayPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string json = JsonSerializer.Serialize(_overlay, new JsonSerializerOptions { WriteIndented = true });
            string tmp = _overlayPath + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, _overlayPath, overwrite: true);
        }
        catch
        {
            // Best-effort persistence
        }
    }
}
