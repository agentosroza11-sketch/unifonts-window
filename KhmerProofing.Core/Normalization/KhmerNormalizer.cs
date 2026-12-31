using System.Text;

namespace KhmerProofing.Core.Normalization;

public sealed record NormalizationDiagnostic(
    int StartIndex,
    int Length,
    string Original,
    string Fixed,
    string ReasonCode,
    string Message);

public sealed record NormalizationResult(
    string NormalizedText,
    IReadOnlyList<NormalizationDiagnostic> Diagnostics,
    int[] NormalizedToOriginalIndex)
{
    public bool HasChanges => Diagnostics.Count > 0;
}

/// <summary>
/// Canonical Khmer Unicode normalizer based on SIL Khmer encoding order.
/// Fixes swapped vowel/Coeng order, split vowels (េ+ា → ោ, េ+ី → ើ), duplicate marks,
/// stray inherent vowels, and detects dotted-circle-causing sequences.
/// </summary>
public static class KhmerNormalizer
{
    /// <summary>
    /// Fast normalization for dictionary lookup: canonical SIL order + NFC + strips zero-width characters.
    /// </summary>
    public static string NormalizeForLookup(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        var result = NormalizeWithDiagnostics(input, stripZeroWidth: true);
        return result.NormalizedText;
    }

    /// <summary>
    /// Document-safe canonical normalization: preserves spaces and intentional ZWSP while fixing
    /// invalid Khmer character ordering, split vowels, and duplicate combining marks.
    /// </summary>
    public static string NormalizeDocumentText(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        return NormalizeWithDiagnostics(input, stripZeroWidth: false).NormalizedText;
    }

    public static NormalizationResult NormalizeWithDiagnostics(string input, bool stripZeroWidth = false)
    {
        if (string.IsNullOrEmpty(input))
        {
            return new NormalizationResult(string.Empty, Array.Empty<NormalizationDiagnostic>(), Array.Empty<int>());
        }

        string nfc = input.Normalize(NormalizationForm.FormC);
        var sb = new StringBuilder(nfc.Length);
        var indexMap = new List<int>(nfc.Length);
        var diagnostics = new List<NormalizationDiagnostic>();

        int i = 0;
        while (i < nfc.Length)
        {
            char c = nfc[i];

            if (stripZeroWidth && KhmerUnicode.IsZeroWidth(c))
            {
                i++;
                continue;
            }

            if (KhmerUnicode.IsInherentVowel(c))
            {
                diagnostics.Add(new NormalizationDiagnostic(
                    i, 1, c.ToString(), string.Empty,
                    "KM_INHERENT_VOWEL",
                    "Removed deprecated invisible Khmer inherent vowel (U+17B4/U+17B5)."));
                i++;
                continue;
            }

            if (KhmerUnicode.IsBaseChar(c))
            {
                int start = i;
                i++;

                // Gather all following combining marks, subscripts, vowels, shifters, and signs
                // belonging to this base consonant.
                while (i < nfc.Length)
                {
                    char next = nfc[i];
                    if (next == KhmerUnicode.Coeng && i + 1 < nfc.Length && KhmerUnicode.IsBaseChar(nfc[i + 1]))
                    {
                        i += 2;
                    }
                    else if (KhmerUnicode.IsDependentVowel(next)
                          || KhmerUnicode.IsCombiningSign(next)
                          || KhmerUnicode.IsInherentVowel(next))
                    {
                        i++;
                    }
                    else
                    {
                        break;
                    }
                }

                string rawCluster = nfc.Substring(start, i - start);
                string fixedCluster = CanonicalizeCluster(rawCluster, start, diagnostics);

                for (int k = 0; k < fixedCluster.Length; k++)
                {
                    sb.Append(fixedCluster[k]);
                    indexMap.Add(Math.Min(start + k, nfc.Length - 1));
                }
            }
            else if (c == KhmerUnicode.Coeng)
            {
                // Orphan COENG not following a base consonant (causes dotted circle ◌)
                diagnostics.Add(new NormalizationDiagnostic(
                    i, 1, c.ToString(), string.Empty,
                    "KM_ORPHAN_COENG",
                    "Found orphan Coeng (្) without a base consonant (causes dotted circle)."));
                if (!stripZeroWidth)
                {
                    sb.Append(c);
                    indexMap.Add(i);
                }
                i++;
            }
            else if (KhmerUnicode.IsDependentVowel(c) || KhmerUnicode.IsCombiningSign(c))
            {
                // Leading dependent vowel / sign without a base consonant (causes dotted circle ◌)
                diagnostics.Add(new NormalizationDiagnostic(
                    i, 1, c.ToString(), c.ToString(),
                    "KM_DOTTED_CIRCLE",
                    $"Dependent Khmer mark '{c}' appears without a preceding base consonant (causes dotted circle)."));
                sb.Append(c);
                indexMap.Add(i);
                i++;
            }
            else
            {
                sb.Append(c);
                indexMap.Add(i);
                i++;
            }
        }

        return new NormalizationResult(sb.ToString(), diagnostics, indexMap.ToArray());
    }

    private static string CanonicalizeCluster(string raw, int startIndex, List<NormalizationDiagnostic> diagnostics)
    {
        if (raw.Length <= 1)
        {
            return raw;
        }

        char baseChar = raw[0];
        bool hasRobat = false;
        var subscripts = new List<char>(2);
        char? shifter = null;
        var vowels = new List<char>(2);
        var signs = new List<char>(2);
        bool hadSplitVowel = false;
        bool hadInherent = false;
        bool hadDuplicate = false;

        int idx = 1;
        while (idx < raw.Length)
        {
            char ch = raw[idx];
            if (KhmerUnicode.IsInherentVowel(ch))
            {
                hadInherent = true;
                idx++;
                continue;
            }

            if (ch == KhmerUnicode.Coeng && idx + 1 < raw.Length && KhmerUnicode.IsBaseChar(raw[idx + 1]))
            {
                char sub = raw[idx + 1];
                if (subscripts.Count < 2)
                {
                    subscripts.Add(sub);
                }
                else
                {
                    hadDuplicate = true;
                }
                idx += 2;
                continue;
            }

            if (ch == KhmerUnicode.Robat)
            {
                if (hasRobat) hadDuplicate = true;
                hasRobat = true;
                idx++;
                continue;
            }

            if (KhmerUnicode.IsRegisterShifter(ch))
            {
                if (shifter.HasValue) hadDuplicate = true;
                shifter = ch;
                idx++;
                continue;
            }

            if (KhmerUnicode.IsDependentVowel(ch))
            {
                if (!vowels.Contains(ch))
                {
                    vowels.Add(ch);
                }
                else
                {
                    hadDuplicate = true;
                }
                idx++;
                continue;
            }

            if (KhmerUnicode.IsCombiningSign(ch))
            {
                if (!signs.Contains(ch))
                {
                    signs.Add(ch);
                }
                else
                {
                    hadDuplicate = true;
                }
                idx++;
                continue;
            }

            idx++;
        }

        // Canonical subscript ordering: Coeng Ro (្រ) must come AFTER other subscripts (e.g., ស្ត្រី)
        if (subscripts.Count == 2 && subscripts[0] == KhmerUnicode.Ro && subscripts[1] != KhmerUnicode.Ro)
        {
            (subscripts[0], subscripts[1]) = (subscripts[1], subscripts[0]);
        }

        // Combine split Khmer vowels into canonical precomposed forms
        if (vowels.Count >= 2)
        {
            bool hasE = vowels.Contains(KhmerUnicode.VowelE);
            if (hasE && vowels.Contains(KhmerUnicode.VowelAa))
            {
                vowels.Remove(KhmerUnicode.VowelE);
                vowels.Remove(KhmerUnicode.VowelAa);
                if (!vowels.Contains(KhmerUnicode.VowelAo)) vowels.Insert(0, KhmerUnicode.VowelAo);
                hadSplitVowel = true;
            }
            else if (hasE && vowels.Contains(KhmerUnicode.VowelIi))
            {
                vowels.Remove(KhmerUnicode.VowelE);
                vowels.Remove(KhmerUnicode.VowelIi);
                if (!vowels.Contains(KhmerUnicode.VowelOe)) vowels.Insert(0, KhmerUnicode.VowelOe);
                hadSplitVowel = true;
            }
            else if (hasE && vowels.Contains(KhmerUnicode.VowelYa))
            {
                vowels.Remove(KhmerUnicode.VowelE);
                hadSplitVowel = true;
            }
            else if (hasE && vowels.Contains(KhmerUnicode.VowelIe))
            {
                vowels.Remove(KhmerUnicode.VowelE);
                hadSplitVowel = true;
            }
        }

        // Order signs canonically: Nikahit (ំ) & diacritics before Reahmuk (ះ) & Yuukaleapintu (ៈ)
        signs.Sort((a, b) => GetSignOrder(a).CompareTo(GetSignOrder(b)));

        // Build canonical cluster: Base → Robat → Subscripts → Shifter → Vowels → Signs
        var rebuilt = new StringBuilder(raw.Length);
        rebuilt.Append(baseChar);
        if (hasRobat)
        {
            rebuilt.Append(KhmerUnicode.Robat);
        }
        foreach (char sub in subscripts)
        {
            rebuilt.Append(KhmerUnicode.Coeng);
            rebuilt.Append(sub);
        }
        if (shifter.HasValue)
        {
            rebuilt.Append(shifter.Value);
        }
        foreach (char v in vowels)
        {
            rebuilt.Append(v);
        }
        foreach (char s in signs)
        {
            rebuilt.Append(s);
        }

        string fixedCluster = rebuilt.ToString();
        if (!string.Equals(raw, fixedCluster, StringComparison.Ordinal))
        {
            string code = hadSplitVowel ? "KM_SPLIT_VOWEL"
                        : hadDuplicate ? "KM_DUPLICATE_MARK"
                        : hadInherent ? "KM_INHERENT_VOWEL"
                        : "KM_CANONICAL_ORDER";

            string msg = code switch
            {
                "KM_SPLIT_VOWEL" => $"Combined split Khmer vowel in '{raw}' → '{fixedCluster}'.",
                "KM_DUPLICATE_MARK" => $"Removed duplicate Khmer mark in '{raw}' → '{fixedCluster}'.",
                "KM_INHERENT_VOWEL" => $"Removed invisible Khmer inherent vowel in '{raw}' → '{fixedCluster}'.",
                _ => $"Fixed Khmer Unicode/Coeng ordering: '{raw}' → '{fixedCluster}'."
            };

            diagnostics.Add(new NormalizationDiagnostic(startIndex, raw.Length, raw, fixedCluster, code, msg));
        }

        return fixedCluster;
    }

    private static int GetSignOrder(char sign) => sign switch
    {
        KhmerUnicode.Nikahit => 1,        // ំ (e.g., ាំ, ុំ)
        '\u17CB' => 2,                    // ់ Bantoc
        '\u17D0' => 3,                    // ័ Samyok Sannya
        '\u17CD' => 4,                    // ៍ Toandakhiat
        '\u17CE' => 5,                    // ៎ Kakabat
        '\u17CF' => 6,                    // ៏ Ahsda
        '\u17D1' => 7,                    // ៑ Viriam
        '\u17DD' => 8,                    // ៝ Atthacan
        KhmerUnicode.Reahmuk => 9,        // ះ
        KhmerUnicode.Yuukaleapintu => 10, // ៈ
        _ => 11
    };
}
