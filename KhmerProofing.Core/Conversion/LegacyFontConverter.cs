using System.Text;
using KhmerProofing.Core.Normalization;

namespace KhmerProofing.Core.Conversion;

/// <summary>
/// Converts legacy non-Unicode Cambodian fonts (Limon S1/R1/F1, ABC, Baidok, Fk) to canonical Khmer Unicode.
/// Handles visual-order pre-base vowels (e.g., 'e' / 'E' / 'é' / 'R' appearing before consonants in Limon)
/// and reorders them into valid Unicode logical order via KhmerNormalizer.
/// </summary>
public static class LegacyFontConverter
{
    private static readonly string[] LegacyFontPrefixes =
        ["Limon", "ABC-", "ABC ", "Baidok", "Fk", "Khek", "Khmer Mondulkiri Legacy", "Tacteing Legacy"];

    private static readonly Dictionary<char, string> LimonMap = new()
    {
        // Base consonants
        ['k'] = "ក", ['x'] = "ខ", ['K'] = "គ", ['X'] = "ឃ", ['g'] = "ង",
        ['c'] = "ច", ['q'] = "ឆ", ['C'] = "ជ", ['Q'] = "ឈ", ['j'] = "ញ",
        ['d'] = "ដ", ['z'] = "ឋ", ['D'] = "ឌ", ['Z'] = "ឍ", ['N'] = "ណ",
        ['t'] = "ត", ['f'] = "ថ", ['T'] = "ទ", ['F'] = "ធ", ['n'] = "ន",
        ['b'] = "ប", ['p'] = "ផ", ['B'] = "ព", ['P'] = "ភ", ['m'] = "ម",
        ['y'] = "យ", ['r'] = "រ", ['l'] = "ល", ['v'] = "វ", ['s'] = "ស",
        ['h'] = "ហ", ['L'] = "ឡ", ['G'] = "អ",

        // Dependent vowels & signs
        ['a'] = "ា", ['i'] = "ិ", ['I'] = "ី", ['w'] = "ឹ", ['W'] = "ឺ",
        ['u'] = "ុ", ['U'] = "ូ", ['Y'] = "ួ", ['e'] = "េ", ['E'] = "ែ",
        ['é'] = "ៃ", ['M'] = "ំ", ['H'] = "ះ", ['£'] = "ៈ",
        [':'] = "៉", ['"'] = "៊", ['\''] = "់", ['&'] = "័", ['_'] = "៍",
        ['+'] = "៎", ['='] = "៏", ['R'] = "្រ",

        // Khmer digits & punctuation
        ['0'] = "០", ['1'] = "១", ['2'] = "២", ['3'] = "៣", ['4'] = "៤",
        ['5'] = "៥", ['6'] = "៦", ['7'] = "៧", ['8'] = "៨", ['9'] = "៩",
        ['.'] = "។", ['?'] = "?", ['!'] = "!", ['>'] = "៕", ['<'] = "ៗ",

        // Common Limon subscript codes (extended ASCII / symbol positions)
        ['á'] = "្ក", ['ç'] = "្ខ", ['Á'] = "្គ", ['Ç'] = "្ឃ", ['¶'] = "្ង",
        ['©'] = "្ច", ['ä'] = "្ឆ", ['¢'] = "្ជ", ['Ä'] = "្ឈ", ['J'] = "្ញ",
        ['þ'] = "្ដ", ['æ'] = "្ឋ", ['Þ'] = "្ឌ", ['Æ'] = "្ឍ", ['Ñ'] = "្ណ",
        ['¼'] = "្ត", ['ß'] = "្ថ", ['½'] = "្ទ", ['§'] = "្ធ", ['ñ'] = "្ន",
        ['|'] = "្ប", ['ö'] = "្ផ", ['\\'] = "្ព", ['Ö'] = "្ភ", ['µ'] = "្ម",
        ['ü'] = "្យ", ['ø'] = "្ល", ['V'] = "្វ", ['S'] = "្ស", ['ð'] = "្ហ", ['A'] = "្អ"
    };

    private static readonly HashSet<char> PreBaseVisualChars = ['e', 'E', 'é', 'R'];

    public static bool IsLegacyKhmerFont(string? fontName)
    {
        if (string.IsNullOrWhiteSpace(fontName)) return false;
        foreach (string prefix in LegacyFontPrefixes)
        {
            if (fontName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Converts a Limon/ABC-encoded string to logical canonical Khmer Unicode.
    /// </summary>
    public static string ConvertLimonToUnicode(string legacyText)
    {
        if (string.IsNullOrEmpty(legacyText)) return string.Empty;

        var sb = new StringBuilder(legacyText.Length * 2);
        var pendingPreBase = new List<string>(2);

        for (int i = 0; i < legacyText.Length; i++)
        {
            char c = legacyText[i];

            // In legacy Limon visual order, 'e' (េ), 'E' (ែ), 'é' (ៃ), and 'R' (្រ) are typed BEFORE the base consonant
            if (PreBaseVisualChars.Contains(c) && LimonMap.TryGetValue(c, out string? preMapped))
            {
                pendingPreBase.Add(preMapped);
                continue;
            }

            if (LimonMap.TryGetValue(c, out string? mapped))
            {
                sb.Append(mapped);

                // If we just emitted a base consonant, flush any pending visual pre-base vowels/Coeng Ro after it
                if (pendingPreBase.Count > 0 && mapped.Length == 1 && KhmerUnicode.IsBaseChar(mapped[0]))
                {
                    foreach (string pre in pendingPreBase)
                    {
                        sb.Append(pre);
                    }
                    pendingPreBase.Clear();
                }
            }
            else
            {
                if (pendingPreBase.Count > 0)
                {
                    foreach (string pre in pendingPreBase) sb.Append(pre);
                    pendingPreBase.Clear();
                }
                sb.Append(c);
            }
        }

        if (pendingPreBase.Count > 0)
        {
            foreach (string pre in pendingPreBase) sb.Append(pre);
        }

        return KhmerNormalizer.NormalizeDocumentText(sb.ToString());
    }
}
