namespace KhmerProofing.Core.Calendar;

public sealed record OfficialHeaderSpec(
    string KingdomLine,
    string MottoLine,
    string TacteingOrnament,
    string DateLine,
    string HeadingFontName,
    string OrnamentFontName,
    string BodyFontName);

/// <summary>
/// Builds standard official Cambodian document headers using fonts already bundled in Unifonts
/// (Khmer OS Muol Light, Tacteing, Khmer OS Siemreap / Battambang).
/// </summary>
public static class OfficialHeaderBuilder
{
    public const string DefaultKingdomLine = "ព្រះរាជាណាចក្រកម្ពុជា";
    public const string DefaultMottoLine = "ជាតិ សាសនា ព្រះមហាក្សត្រ";
    public const string DefaultTacteingOrnament = "3"; // Standard centered Tacteing decorative flourish glyph
    public const string DefaultHeadingFont = "Khmer OS Muol Light";
    public const string DefaultOrnamentFont = "Tacteing";
    public const string DefaultBodyFont = "Khmer OS Siemreap";

    public static OfficialHeaderSpec CreateFormalHeader(
        DateOnly date,
        string location = "រាជធានីភ្នំពេញ",
        string headingFont = DefaultHeadingFont,
        string bodyFont = DefaultBodyFont)
    {
        var lunar = KhmerLunarCalendar.FromGregorian(date);
        string dateLine = lunar.FormatOfficialWithSolar(location);
        return new OfficialHeaderSpec(
            DefaultKingdomLine,
            DefaultMottoLine,
            DefaultTacteingOrnament,
            dateLine,
            headingFont,
            DefaultOrnamentFont,
            bodyFont);
    }
}
