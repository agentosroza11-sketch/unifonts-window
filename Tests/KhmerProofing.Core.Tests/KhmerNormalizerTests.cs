using KhmerProofing.Core.Normalization;
using Xunit;

namespace KhmerProofing.Core.Tests;

public class KhmerNormalizerTests
{
    [Fact]
    public void NormalizesSplitVowelEPlusAaToAo()
    {
        // ក + េ + ា -> កោ
        string broken = "ក\u17C1\u17B6";
        var res = KhmerNormalizer.NormalizeWithDiagnostics(broken);
        Assert.Equal("កោ", res.NormalizedText);
        Assert.True(res.HasChanges);
        Assert.Contains(res.Diagnostics, d => d.ReasonCode == "KM_SPLIT_VOWEL");
    }

    [Fact]
    public void FixesSwappedVowelBeforeSubscript()
    {
        // ក + េ + ្ + ម (vowel typed before subscript) -> ក្មេ
        string broken = "ក\u17C1\u17D2ម";
        var res = KhmerNormalizer.NormalizeWithDiagnostics(broken);
        Assert.Equal("ក្មេ", res.NormalizedText);
        Assert.Contains(res.Diagnostics, d => d.ReasonCode == "KM_CANONICAL_ORDER");
    }

    [Fact]
    public void FixesCoengRoSubscriptOrder()
    {
        // ស + ្រ + ្ត + ី -> ស្ត្រី (Coeng Ro must follow Coeng Ta)
        string broken = "ស\u17D2រ\u17D2តី";
        string fixedText = KhmerNormalizer.NormalizeDocumentText(broken);
        Assert.Equal("ស្ត្រី", fixedText);
    }

    [Fact]
    public void DetectsOrphanDependentVowelDottedCircle()
    {
        string broken = " ា";
        var res = KhmerNormalizer.NormalizeWithDiagnostics(broken);
        Assert.Contains(res.Diagnostics, d => d.ReasonCode == "KM_DOTTED_CIRCLE");
    }

    [Fact]
    public void StripsZeroWidthCharsInLookupNormalizationOnly()
    {
        string input = "ភាសា\u200Bខ្មែរ";
        Assert.Equal("ភាសាខ្មែរ", KhmerNormalizer.NormalizeForLookup(input));
        Assert.Equal(input, KhmerNormalizer.NormalizeDocumentText(input));
    }

    [Fact]
    public void SplitsKhmerGraphemeClustersWithoutBreakingSubscripts()
    {
        var clusters = KhmerGraphemeCluster.SplitStrings("ស្ត្រី");
        Assert.Single(clusters);
        Assert.Equal("ស្ត្រី", clusters[0]);
    }
}
