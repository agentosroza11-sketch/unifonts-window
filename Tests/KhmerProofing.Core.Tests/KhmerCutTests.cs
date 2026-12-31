using KhmerProofing.Core.Proofing;
using KhmerProofing.Core.Tokenization;
using Xunit;

namespace KhmerProofing.Core.Tests;

public class KhmerCutTests
{
    private const string SampleText =
        "ខួបឆ្នាំទី២៨! ២៣ តុលា ស្មារតីផ្សះផ្សាជាតិរវាងខ្មែរនិងខ្មែរ ឈានទៅបញ្ចប់សង្រ្គាម នាំពន្លឺសន្តិភាព និងការរួបរួមជាថ្មី";

    [Fact]
    public void SentenceTokenizeMatchesKhmerNltkExactly()
    {
        var sentences = KhmerCut.SentenceTokenize(SampleText);

        Assert.Equal(
            [
                "ខួបឆ្នាំទី២៨!",
                "២៣ តុលា ស្មារតីផ្សះផ្សាជាតិរវាងខ្មែរនិងខ្មែរ ឈានទៅបញ្ចប់សង្រ្គាម នាំពន្លឺសន្តិភាព និងការរួបរួមជាថ្មី"
            ],
            sentences);
    }

    [Fact]
    public void WordTokenizeMatchesKhmerNltkCrfModelExactly()
    {
        string modelPath = Path.Combine(AppContext.BaseDirectory, "Resources", "khmercut_crf.bin.gz");
        Assert.True(File.Exists(modelPath), $"Expected bundled khmercut_crf.bin.gz at {modelPath}");

        var cut = KhmerCut.CreateDefault(modelPath);
        Assert.True(cut.HasCrfModel);

        var tokens = cut.WordTokenize(SampleText);

        Assert.Equal(
            [
                "ខួប", "ឆ្នាំ", "ទី", "២៨", "!", " ", "២៣", " ", "តុលា", " ",
                "ស្មារតី", "ផ្សះផ្សា", "ជាតិ", "រវាង", "ខ្មែរ", "និង", "ខ្មែរ", " ",
                "ឈាន", "ទៅ", "បញ្ចប់", "សង្រ្គាម", " ", "នាំ", "ពន្លឺ", "សន្តិភាព", " ",
                "និង", "ការរួបរួម", "ជាថ្មី"
            ],
            tokens);
    }

    [Fact]
    public void KhmerCutSpellCheckerCutsParagraphAndChecksAgainstKhmerDictionary()
    {
        string resDir = Path.Combine(AppContext.BaseDirectory, "Resources");
        var engine = KhmerProofingEngine.CreateDefault(
            dataDirectory: Path.Combine(Path.GetTempPath(), $"khmercut-spell-{Guid.NewGuid():N}"),
            externalCsvDictionaryPath: resDir);

        Assert.True(engine.Cut.HasCrfModel);

        // Paragraph with misspelled word ដំណើតការ -> KhmerCut isolates ដំណើតការ and suggests ដំណើរការ
        string para = "ពិនិត្យអក្ខរាវិរុទ្ធ ដូចជាដំណើតការមិនល្អ។";
        var issues = engine.Spelling.CheckText(para);
        Assert.Contains(issues, i => i.Word == "ដំណើតការ" && i.Suggestions.Contains("ដំណើរការ"));

        // Verify exact span offsets in original paragraph
        var issue = issues.First(i => i.Word == "ដំណើតការ");
        Assert.Equal("ដំណើតការ", para.Substring(issue.StartIndex, issue.Length));
    }
}
