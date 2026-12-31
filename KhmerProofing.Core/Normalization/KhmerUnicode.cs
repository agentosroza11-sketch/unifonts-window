namespace KhmerProofing.Core.Normalization;

/// <summary>
/// Unicode code point classification helpers for Khmer script (U+1780..U+17FF, U+19E0..U+19FF).
/// </summary>
public static class KhmerUnicode
{
    public const char Coeng = '\u17D2';      // ្
    public const char Ro = '\u179A';         // រ
    public const char Ta = '\u178F';         // ត
    public const char Da = '\u178A';         // ដ
    public const char Robat = '\u17CC';      // ៌
    public const char Muusikatoan = '\u17C9';// ៉
    public const char Triisap = '\u17CA';    // ៊
    public const char Nikahit = '\u17C6';    // ំ
    public const char Reahmuk = '\u17C7';    // ះ
    public const char Yuukaleapintu = '\u17C8'; // ៈ
    public const char VowelAa = '\u17B6';    // ា
    public const char VowelIi = '\u17B8';    // ី
    public const char VowelU = '\u17BB';     // ុ
    public const char VowelOe = '\u17BE';    // ើ
    public const char VowelYa = '\u17BF';    // ៀ
    public const char VowelIe = '\u17C0';    // ឿ
    public const char VowelE = '\u17C1';     // េ
    public const char VowelAo = '\u17C4';    // ោ
    public const char Khan = '\u17D4';       // ។
    public const char Bariyoosan = '\u17D5'; // ៕
    public const char LekToo = '\u17D7';     // ៗ
    public const char Zwsp = '\u200B';
    public const char Zwnj = '\u200C';
    public const char Zwj = '\u200D';
    public const char Bom = '\uFEFF';

    public static bool IsKhmerChar(char c) =>
        (c >= '\u1780' && c <= '\u17FF') || (c >= '\u19E0' && c <= '\u19FF');

    public static bool IsKhmerLetterOrMark(char c) =>
        (c >= '\u1780' && c <= '\u17D3') || c == '\u17DD';

    public static bool IsConsonant(char c) => c >= '\u1780' && c <= '\u17A2';

    public static bool IsIndependentVowel(char c) => c >= '\u17A3' && c <= '\u17B3';

    public static bool IsBaseChar(char c) => IsConsonant(c) || IsIndependentVowel(c);

    public static bool IsDependentVowel(char c) => c >= '\u17B6' && c <= '\u17C5';

    public static bool IsRegisterShifter(char c) => c == Muusikatoan || c == Triisap;

    public static bool IsCombiningSign(char c) =>
        (c >= '\u17C6' && c <= '\u17D1') || c == '\u17D3' || c == '\u17DD';

    public static bool IsKhmerDigit(char c) => c >= '\u17E0' && c <= '\u17E9';

    public static bool IsKhmerPunctuation(char c) =>
        (c >= '\u17D4' && c <= '\u17DC');

    public static bool IsZeroWidth(char c) =>
        c == Zwsp || c == Zwnj || c == Zwj || c == Bom;

    public static bool IsInherentVowel(char c) => c == '\u17B4' || c == '\u17B5';

    public static bool ContainsKhmer(ReadOnlySpan<char> text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            if (IsKhmerChar(text[i]))
            {
                return true;
            }
        }
        return false;
    }

    public static bool IsCombiningOrCoeng(char c) =>
        c == Coeng || IsDependentVowel(c) || IsCombiningSign(c) || IsInherentVowel(c);
}
