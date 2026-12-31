using KhmerProofing.Core.Dictionary;
using KhmerProofing.Core.Proofing;
using Xunit;

namespace KhmerProofing.Core.Tests;

public class ProofingEngineTests
{
    [Fact]
    public void SegmentsContinuousKhmerSentenceAccurately()
    {
        var engine = CreateInMemoryEngine();
        var tokens = engine.Segmenter.Segment("ខ្ញុំស្រឡាញ់ភាសាខ្មែរ");
        Assert.Equal(["ខ្ញុំ", "ស្រឡាញ់", "ភាសាខ្មែរ"], tokens);
    }

    [Fact]
    public void InsertsAndCleansZwspAtWordBoundaries()
    {
        var engine = CreateInMemoryEngine();
        string withZwsp = engine.Segmenter.InsertWordBreakZwsp("ខ្ញុំស្រឡាញ់ប្រទេសកម្ពុជា");
        Assert.Contains('\u200B', withZwsp);
        Assert.Equal("ខ្ញុំស្រឡាញ់ប្រទេសកម្ពុជា", KhmerSegmenter.CleanZwsp(withZwsp));
    }

    [Fact]
    public void SymSpellAndConfusionMatrixFixCoengTaVsDaTypo()
    {
        var engine = CreateInMemoryEngine();
        // ស្ដ្រី (Coeng Da ្ដ) instead of ស្ត្រី (Coeng Ta ្ត)
        var suggestions = engine.Suggestions.SuggestSpellingCorrections("ស្ដ្រី");
        Assert.NotEmpty(suggestions);
        Assert.Equal("ស្ត្រី", suggestions[0].Word);
    }

    [Fact]
    public void PrefixAndAdaptiveSuggestionsBoostAcceptedWords()
    {
        var engine = CreateInMemoryEngine();
        var before = engine.Suggestions.SuggestForTyping("កក");
        Assert.Contains(before, s => s.Word == "កករ");

        for (int i = 0; i < 15; i++)
        {
            engine.Adaptive.RecordAccepted("កករ");
        }

        var after = engine.Suggestions.SuggestForTyping("កក");
        Assert.Equal("កករ", after[0].Word);
    }

    [Fact]
    public void DictionarySupportsUserCrudDocumentIsolationAndCsvRoundTrip()
    {
        var repo = DictionaryRepository.CreateWithBuiltInSeed();
        Assert.False(repo.Contains("អេជិនថិច"));

        repo.AddOrUpdateUserEntry("អេជិនថិច", "n", "", "Agentech");
        Assert.True(repo.Contains("អេជិនថិច"));

        repo.SetActiveDocument("doc-A");
        repo.AddDocumentEntry("កិច្ចសន្យាពិសេស", "doc-A");
        Assert.True(repo.Contains("កិច្ចសន្យាពិសេស"));

        repo.SetActiveDocument("doc-B");
        Assert.False(repo.Contains("កិច្ចសន្យាពិសេស"));

        string tempCsv = Path.Combine(Path.GetTempPath(), $"khmer-dict-test-{Guid.NewGuid():N}.csv");
        try
        {
            KhmerDictionaryLoader.ExportToCsv(tempCsv, repo.GetAllEntries());
            var reloaded = KhmerDictionaryLoader.LoadFromFile(tempCsv);
            Assert.Contains(reloaded, e => e.Word == "អេជិនថិច");
        }
        finally
        {
            if (File.Exists(tempCsv)) File.Delete(tempCsv);
        }
    }

    [Fact]
    public void GrammarCheckerDetectsDuplicateWordsRepeatedPunctuationAndMixedNumerals()
    {
        var engine = CreateInMemoryEngine();
        string text = "ខ្ញុំ ខ្ញុំ សរសេរឯកសារ 123 និង ៤៥៦ ។។";
        var issues = engine.Grammar.CheckText(text);

        Assert.Contains(issues, i => i.RuleId == "KM_DUPLICATE_WORD");
        Assert.Contains(issues, i => i.RuleId == "KM_REPEATED_PUNCT");
        Assert.Contains(issues, i => i.RuleId == "KM_MIXED_NUMERALS");
    }

    [Fact]
    public void LoadsFullRacKhmerDictionary44kWithSubwordsAndDefinitionsFast()
    {
        string csvPath = Path.Combine(AppContext.BaseDirectory, "Resources", "RAC-Khmer-Dict-2022.csv");
        Assert.True(File.Exists(csvPath), $"Expected bundled RAC-Khmer-Dict-2022.csv at {csvPath}");

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var engine = KhmerProofingEngine.CreateDefault(
            dataDirectory: Path.Combine(Path.GetTempPath(), $"khmer-rac-test-{Guid.NewGuid():N}"),
            externalCsvDictionaryPath: csvPath);
        sw.Stop();

        // RAC-Khmer-Dict-2022 has ~44,706 rows across ~30k+ unique main words + subwords
        Assert.True(engine.Dictionary.Count > 25_000, $"Expected > 25,000 unique Khmer words, got {engine.Dictionary.Count}");
        Assert.True(sw.ElapsedMilliseconds < 5000, $"Expected fast load (< 5s), took {sw.ElapsedMilliseconds} ms");

        // Verify main headword + level-2 compound subwords + pronunciation + Khmer definition
        Assert.True(engine.Dictionary.TryGetEntry("កកស្ទះ", out var subEntry));
        Assert.Equal("[កក-ស្ទះ]", subEntry.Pronunciation);
        Assert.Equal("កិ.", subEntry.Pos);
        Assert.Contains("ចរាចរណ៍", subEntry.Definition);

        Assert.True(engine.Dictionary.TryGetEntry("កករចិត្ត", out _));
        Assert.True(engine.Dictionary.TryGetEntry("កកាយ", out _));

        // Verify prefix lookup & SymSpell work fast on full 38k+ dictionary (including សាលា!)
        var suggestions = engine.Suggestions.SuggestForTyping("សាលា");
        Assert.NotEmpty(suggestions);
        Assert.Contains(suggestions, s => s.Word.StartsWith("សាលា", StringComparison.Ordinal));
        Assert.True(engine.Dictionary.Count > 35_000, $"Expected > 35,000 unique Khmer words from 44k RAC CSV, got {engine.Dictionary.Count}");
    }

    [Fact]
    public void SpellingCheckerCatchesMisspelledKhmerWordAgainstFullRacDictionary()
    {
        string csvPath = Path.Combine(AppContext.BaseDirectory, "Resources", "RAC-Khmer-Dict-2022.csv");
        Assert.True(File.Exists(csvPath));

        var engine = KhmerProofingEngine.CreateDefault(
            dataDirectory: Path.Combine(Path.GetTempPath(), $"khmer-spell-test-{Guid.NewGuid():N}"),
            externalCsvDictionaryPath: csvPath);

        // Standalone misspelled word: ដំណើតការ -> should suggest ដំណើរការ from RAC Khmer Dictionary
        var standaloneIssues = engine.Spelling.CheckText("ដំណើតការ");
        Assert.Contains(standaloneIssues, i => i.Word == "ដំណើតការ" && i.Suggestions.Contains("ដំណើរការ"));

        // Continuous Khmer text without spaces: ដូចជាដំណើតការមិនល្អ -> should recover & flag ដំណើតការ -> ដំណើរការ
        var sentenceIssues = engine.Spelling.CheckText("ពិនិត្យអក្ខរាវិរុទ្ធ ដូចជាដំណើតការមិនល្អ");
        Assert.Contains(sentenceIssues, i => i.Word == "ដំណើតការ" && i.Suggestions.Contains("ដំណើរការ"));

        // Correct Khmer sentence using RAC dictionary words -> 0 spelling errors
        var cleanIssues = engine.Spelling.CheckText("ពិនិត្យអក្ខរាវិរុទ្ធ ដូចជាដំណើរការល្អ");
        Assert.DoesNotContain(cleanIssues, i => i.Kind == ProofingIssueKind.Spelling);
    }

    private static KhmerProofingEngine CreateInMemoryEngine()
    {
        var repo = DictionaryRepository.CreateWithBuiltInSeed();
        var bigrams = BigramModel.CreateBuiltInSeed();
        var adaptive = new AdaptiveDictionary();
        return new KhmerProofingEngine(repo, bigrams, adaptive);
    }
}
