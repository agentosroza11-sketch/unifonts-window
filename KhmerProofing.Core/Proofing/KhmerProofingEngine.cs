using KhmerProofing.Core.Conversion;
using KhmerProofing.Core.Dictionary;
using KhmerProofing.Core.Tokenization;

namespace KhmerProofing.Core.Proofing;

/// <summary>
/// High-level facade bundling DictionaryRepository, BigramModel, AdaptiveDictionary,
/// KhmerCut (CRF word/sentence tokenizer), KhmerSegmenter, SuggestionEngine, SpellingChecker,
/// GrammarChecker, and Transliterator. Shared by KhmerWordAddIn and Unifonts WinUI 3 app.
/// </summary>
public sealed class KhmerProofingEngine
{
    public DictionaryRepository Dictionary { get; }
    public BigramModel Bigrams { get; }
    public AdaptiveDictionary Adaptive { get; }
    public KhmerCut Cut { get; }
    public KhmerSegmenter Segmenter { get; }
    public SuggestionEngine Suggestions { get; }
    public SpellingChecker Spelling { get; }
    public GrammarChecker Grammar { get; }
    public Transliterator Transliterator { get; }

    public KhmerProofingEngine(
        DictionaryRepository dictionary,
        BigramModel bigrams,
        AdaptiveDictionary adaptive,
        KhmerCut? khmerCut = null)
    {
        Dictionary = dictionary;
        Bigrams = bigrams;
        Adaptive = adaptive;
        Cut = khmerCut ?? new KhmerCut(null);
        Segmenter = new KhmerSegmenter(dictionary, bigrams);
        Suggestions = new SuggestionEngine(dictionary, bigrams, adaptive);
        Spelling = new SpellingChecker(dictionary, Segmenter, Suggestions, Cut);
        Grammar = new GrammarChecker(Segmenter);
        Transliterator = new Transliterator(adaptive);
    }

    public static string GetDefaultDataDirectory() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Unifonts",
            "KhmerProofing");

    public static KhmerProofingEngine CreateDefault(string? dataDirectory = null, string? externalCsvDictionaryPath = null)
    {
        string dir = dataDirectory ?? GetDefaultDataDirectory();
        Directory.CreateDirectory(dir);

        string overlayPath = Path.Combine(dir, "user_dictionary.json");
        string adaptivePath = Path.Combine(dir, "adaptive_stats.json");

        var repo = new DictionaryRepository(overlayPath);
        var entries = new List<DictEntry>();

        // Auto-discover ALL *.csv dictionaries (RAC-Khmer-Dict-2022.csv + any additional *.csv packs)
        // reliably even inside COM host (WINWORD.EXE), where AppContext.BaseDirectory points to Office16.
        var csvFiles = DiscoverDictionaryCsvFiles(dir, externalCsvDictionaryPath);
        foreach (string csvPath in csvFiles)
        {
            try
            {
                entries.AddRange(KhmerDictionaryLoader.LoadFromFile(csvPath, DictEntrySource.Base));
            }
            catch
            {
                // Skip unreadable or malformed CSV without blocking other dictionaries
            }
        }

        // Merge all RAC definitions + senses cleanly and preserve high-frequency ranking for common words
        var racMap = new Dictionary<string, DictEntry>(StringComparer.Ordinal);
        foreach (var e in entries)
        {
            if (!racMap.TryGetValue(e.NormalizedWord, out var existing))
            {
                racMap[e.NormalizedWord] = e;
            }
            else if (!string.IsNullOrEmpty(e.Definition) && !existing.Definition.Contains(e.Definition, StringComparison.Ordinal))
            {
                string combinedDef = string.IsNullOrEmpty(existing.Definition)
                    ? e.Definition
                    : $"{existing.Definition} | {e.Definition}";
                racMap[e.NormalizedWord] = existing with
                {
                    Definition = combinedDef,
                    Frequency = Math.Max(existing.Frequency, e.Frequency)
                };
            }
        }

        foreach (var seed in KhmerDictionaryLoader.CreateBuiltInSeedEntries())
        {
            if (racMap.TryGetValue(seed.NormalizedWord, out var rac))
            {
                racMap[seed.NormalizedWord] = rac with { Frequency = Math.Max(rac.Frequency, seed.Frequency) };
            }
            else
            {
                racMap[seed.NormalizedWord] = seed;
            }
        }

        repo.LoadBaseEntries(racMap.Values);

        var bigrams = BigramModel.CreateBuiltInSeed();
        var adaptive = new AdaptiveDictionary(adaptivePath);
        string? crfHint = !string.IsNullOrWhiteSpace(externalCsvDictionaryPath)
            ? (Directory.Exists(externalCsvDictionaryPath) ? externalCsvDictionaryPath : Path.GetDirectoryName(externalCsvDictionaryPath))
            : dir;
        var khmerCut = KhmerCut.CreateDefault(crfHint);
        return new KhmerProofingEngine(repo, bigrams, adaptive, khmerCut);
    }

    public static List<string> DiscoverDictionaryCsvFiles(string dataDirectory, string? externalCsvPathOrDir = null)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var discovered = new List<string>();

        void AddFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return;
            string full = Path.GetFullPath(path);
            if (seen.Add(full)) discovered.Add(full);
        }

        void AddDirectoryCsvs(string? directory)
        {
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory)) return;
            try
            {
                foreach (string file in Directory.GetFiles(directory, "*.csv", SearchOption.TopDirectoryOnly)
                    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                {
                    AddFile(file);
                }
            }
            catch
            {
                // Ignore inaccessible directories
            }
        }

        if (!string.IsNullOrWhiteSpace(externalCsvPathOrDir))
        {
            if (File.Exists(externalCsvPathOrDir))
            {
                AddFile(externalCsvPathOrDir);
                AddDirectoryCsvs(Path.GetDirectoryName(externalCsvPathOrDir));
            }
            else if (Directory.Exists(externalCsvPathOrDir))
            {
                AddDirectoryCsvs(externalCsvPathOrDir);
            }
        }

        string? asmDir = Path.GetDirectoryName(typeof(KhmerProofingEngine).Assembly.Location);
        if (!string.IsNullOrEmpty(asmDir))
        {
            AddDirectoryCsvs(Path.Combine(asmDir, "Resources"));
        }

        AddDirectoryCsvs(Path.Combine(AppContext.BaseDirectory, "Resources"));
        AddDirectoryCsvs(dataDirectory);
        AddDirectoryCsvs(Path.Combine(dataDirectory, "Dictionaries"));

        return discovered;
    }
}
