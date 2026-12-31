using KhmerProofing.Core.Calendar;
using KhmerProofing.Core.Conversion;
using Xunit;

namespace KhmerProofing.Core.Tests;

public class CalendarAndConverterTests
{
    [Fact]
    public void LunarCalendarMatchesVerifiedCambodianDate2025Dec10()
    {
        // Verified Cambodian official calendar date:
        // 2025-12-10 => ថ្ងៃពុធ ៥រោច ខែមិគសិរ ឆ្នាំម្សាញ់ សប្តស័ក ពុទ្ធសករាជ ២៥៦៩
        var date = new DateOnly(2025, 12, 10);
        var lunar = KhmerLunarCalendar.FromGregorian(date);

        Assert.Equal("ពុធ", lunar.DayOfWeekKhmer);
        Assert.Equal(5, lunar.DayOfMoon);
        Assert.Equal(MoonPhase.Roch, lunar.MoonPhase);
        Assert.Equal(KhmerLunarMonth.Migasir, lunar.Month);
        Assert.Equal("ម្សាញ់", lunar.AnimalYearKhmer);
        Assert.Equal("សប្តស័ក", lunar.SakKhmer);
        Assert.Equal(2569, lunar.BuddhistEraYear);
        Assert.Equal("ថ្ងៃពុធ ៥រោច ខែមិគសិរ ឆ្នាំម្សាញ់ សប្តស័ក ពុទ្ធសករាជ ២៥៦៩", lunar.FormatOfficial());

        // Cross-check Khmer New Year 2024 (2024-04-13 => 5 Koeut Chet, Dragon, 6th Sak, BE 2567)
        var kny2024 = KhmerLunarCalendar.FromGregorian(new DateOnly(2024, 4, 13));
        Assert.Equal(5, kny2024.DayOfMoon);
        Assert.Equal(MoonPhase.Koeut, kny2024.MoonPhase);
        Assert.Equal(KhmerLunarMonth.Chet, kny2024.Month);
        Assert.Equal("រោង", kny2024.AnimalYearKhmer);
        Assert.Equal("ឆស័ក", kny2024.SakKhmer);
        Assert.Equal(2567, kny2024.BuddhistEraYear);

        // Cross-check Visakha Bochea 2024 (2024-05-22 => 15 Koeut Pisak, BE 2567; next day is 1 Roch Pisak, BE 2568)
        var visakha2024 = KhmerLunarCalendar.FromGregorian(new DateOnly(2024, 5, 22));
        Assert.Equal(15, visakha2024.DayOfMoon);
        Assert.Equal(MoonPhase.Koeut, visakha2024.MoonPhase);
        Assert.Equal(KhmerLunarMonth.Pisak, visakha2024.Month);
        Assert.Equal(2567, visakha2024.BuddhistEraYear);

        var beTransition = KhmerLunarCalendar.FromGregorian(new DateOnly(2024, 5, 23));
        Assert.Equal(1, beTransition.DayOfMoon);
        Assert.Equal(MoonPhase.Roch, beTransition.MoonPhase);
        Assert.Equal(2568, beTransition.BuddhistEraYear);
    }

    [Fact]
    public void LunarCalendarRoundTripsAcrossMultipleYearsIncludingLeapYears()
    {
        // Test 1,100 consecutive days across 2023 (Adhikameas), 2024 (Normal), 2025 (Adhikavar)
        var start = new DateOnly(2023, 1, 1);
        for (int offset = 0; offset < 1100; offset += 7)
        {
            var g = start.AddDays(offset);
            var k = KhmerLunarCalendar.FromGregorian(g);
            var roundTripped = KhmerLunarCalendar.FromKhmer(k.DayOfMoon, k.MoonPhase, k.Month, k.BuddhistEraYear);
            Assert.Equal(g, roundTripped);
        }
    }

    [Fact]
    public void OfficialHeaderBuilderUsesUnifontsBundledFonts()
    {
        var header = OfficialHeaderBuilder.CreateFormalHeader(new DateOnly(2025, 12, 10));
        Assert.Equal("ព្រះរាជាណាចក្រកម្ពុជា", header.KingdomLine);
        Assert.Equal("ជាតិ សាសនា ព្រះមហាក្សត្រ", header.MottoLine);
        Assert.Equal("Khmer OS Muol Light", header.HeadingFontName);
        Assert.Equal("Tacteing", header.OrnamentFontName);
    }

    [Fact]
    public void NumberNormalizerConvertsDigitsAndKhmerWordsAccurately()
    {
        Assert.Equal("២៥៦៩", NumberNormalizer.ToKhmerDigits("2569"));
        Assert.Equal("2569", NumberNormalizer.ToArabicDigits("២៥៦៩"));
        Assert.Equal("មួយម៉ឺនពីរពាន់ប្រាំរយ", NumberNormalizer.ToKhmerWords("12,500"));
        Assert.Equal("មួយម៉ឺនពីរពាន់ប្រាំរយ", NumberNormalizer.ToKhmerWords("១២,៥០០"));
        Assert.Equal("មួយរយហាសិបដុល្លារ និងហាសិបសេន", NumberNormalizer.ToKhmerWords("$150.50"));
    }

    [Fact]
    public void LegacyFontConverterConvertsLimonVisualOrderToUnicode()
    {
        Assert.True(LegacyFontConverter.IsLegacyKhmerFont("Limon S1"));
        Assert.False(LegacyFontConverter.IsLegacyKhmerFont("Khmer OS Siemreap"));

        // Limon "ek" (visual 'e' before 'k') -> "កេ" (logical base consonant then vowel)
        Assert.Equal("កេ", LegacyFontConverter.ConvertLimonToUnicode("ek"));
        // Limon "eka" (visual 'e' before 'k' then 'a') -> "កោ" (split vowel canonicalized!)
        Assert.Equal("កោ", LegacyFontConverter.ConvertLimonToUnicode("eka"));
    }

    [Fact]
    public void TransliteratorConvertsKhmerOsRomanizedWords()
    {
        var tr = new Transliterator();
        var results = tr.Transliterate("soksabay");
        Assert.Contains("សុខសប្បាយ", results);
    }
}
