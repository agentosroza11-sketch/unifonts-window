using System.Text;

namespace KhmerProofing.Core.Normalization;

/// <summary>
/// Represents a single Khmer syllable/grapheme cluster with its original source span.
/// </summary>
public readonly record struct KhmerCluster(string Text, int StartIndex, int Length)
{
    public int EndIndex => StartIndex + Length;
    public bool IsKhmer => Text.Length > 0 && KhmerUnicode.IsKhmerLetterOrMark(Text[0]);
}

/// <summary>
/// Splits Khmer text into grapheme clusters (base consonant + subscripts + vowels + diacritics)
/// so edit distance, highlighting, and segmentation never split inside a syllable cluster.
/// </summary>
public static class KhmerGraphemeCluster
{
    public static List<KhmerCluster> Split(string text)
    {
        var clusters = new List<KhmerCluster>();
        if (string.IsNullOrEmpty(text))
        {
            return clusters;
        }

        int i = 0;
        while (i < text.Length)
        {
            int start = i;
            char c = text[i];

            if (KhmerUnicode.IsBaseChar(c))
            {
                i++;
                while (i < text.Length)
                {
                    char next = text[i];
                    if (next == KhmerUnicode.Coeng && i + 1 < text.Length && KhmerUnicode.IsBaseChar(text[i + 1]))
                    {
                        i += 2; // consume COENG + subscript consonant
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
                clusters.Add(new KhmerCluster(text.Substring(start, i - start), start, i - start));
            }
            else
            {
                // Single non-base char (Latin, digit, punctuation, space, stray mark)
                if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    i += 2;
                }
                else
                {
                    i++;
                }
                clusters.Add(new KhmerCluster(text.Substring(start, i - start), start, i - start));
            }
        }

        return clusters;
    }

    public static List<string> SplitStrings(string text)
    {
        var clusters = Split(text);
        var result = new List<string>(clusters.Count);
        foreach (var c in clusters)
        {
            result.Add(c.Text);
        }
        return result;
    }
}
