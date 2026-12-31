using System.Text;
using System.Text.RegularExpressions;
using KhmerProofing.Core.Normalization;

namespace KhmerProofing.Core.Tokenization;

public readonly record struct KhmerCutToken(
    string Text,
    int StartIndex,
    int Length,
    bool IsKhmer)
{
    public int EndIndex => StartIndex + Length;
}

/// <summary>
/// Pure C# port of VietHoang1512/khmer-nltk (sentence_tokenize + KCC CRF word_tokenize).
/// Cuts Khmer paragraphs into sentences and accurate word tokens (with exact document offsets)
/// for spell checking in Microsoft Word without any Python dependency.
/// </summary>
public sealed partial class KhmerCut
{
    private const char Zwsp = '\u200B';
    private const string KhConst = "កខគឃងចឆជឈញដឋឌឍណតថទធនបផពភមយរលវឝឞសហឡអឣឤឥឦឧឨឩឪឫឬឭឮឯឰឱឲឳ";
    private const string KhVowel = "឴឵ាិីឹឺុូួើឿៀេែៃោៅ\u17C6\u17C7\u17C8";
    private const string KhSub = "្";
    private const string KhDiac = "\u17C9\u17CA\u17CB\u17CC\u17CD\u17CE\u17CF\u17D0";
    private const string KhSym = "៕។៛ៗ៚៙៘,.? ";
    private const string KhNumber = "០១២៣៤៥៦៧៨៩0123456789";
    private const string KhLunar = "᧠᧡᧢᧣᧤᧥᧦᧧᧨᧩᧪᧫᧬᧭᧮᧯᧰᧱᧲᧳᧴᧵᧶᧷᧸᧹᧺᧻᧼᧽᧾᧿";
    private const string EnChars = "abcdefghijklmnopqrstuvwxyz0123456789";

    private static readonly HashSet<char> KhConstSet = new(KhConst);
    private static readonly HashSet<char> KhVowelSet = new(KhVowel);
    private static readonly HashSet<char> KhSubSet = new(KhSub);
    private static readonly HashSet<char> KhDiacSet = new(KhDiac);
    private static readonly HashSet<char> KhSymSet = new(KhSym);
    private static readonly HashSet<char> KhNumberSet = new(KhNumber);
    private static readonly HashSet<char> KhLunarSet = new(KhLunar);
    private static readonly HashSet<char> EnSet = new(EnChars);

    private readonly KhmerCutCrfModel? _model;

    public bool HasCrfModel => _model != null;

    public KhmerCut(KhmerCutCrfModel? model)
    {
        _model = model;
    }

    public static KhmerCut CreateDefault(string? modelPathOrDir = null)
    {
        string? resolved = ResolveModelPath(modelPathOrDir);
        if (resolved != null && File.Exists(resolved))
        {
            return new KhmerCut(KhmerCutCrfModel.LoadFromCompactFile(resolved));
        }
        return new KhmerCut(null);
    }

    public static string? ResolveModelPath(string? modelPathOrDir = null)
    {
        const string fileName = "khmercut_crf.bin.gz";
        var candidates = new List<string>();

        if (!string.IsNullOrWhiteSpace(modelPathOrDir))
        {
            if (File.Exists(modelPathOrDir)) return modelPathOrDir;
            if (Directory.Exists(modelPathOrDir))
            {
                candidates.Add(Path.Combine(modelPathOrDir, fileName));
                candidates.Add(Path.Combine(modelPathOrDir, "Resources", fileName));
            }
        }

        string? asmDir = Path.GetDirectoryName(typeof(KhmerCut).Assembly.Location);
        if (!string.IsNullOrEmpty(asmDir))
        {
            candidates.Add(Path.Combine(asmDir, "Resources", fileName));
            candidates.Add(Path.Combine(asmDir, fileName));
        }

        candidates.Add(Path.Combine(AppContext.BaseDirectory, "Resources", fileName));
        candidates.Add(Path.Combine(AppContext.BaseDirectory, fileName));
        candidates.Add(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Unifonts",
            "KhmerProofing",
            fileName));

        return candidates.FirstOrDefault(File.Exists);
    }

    /// <summary>
    /// Exact port of khmernltk.sentence_tokenize(text).
    /// </summary>
    public static List<string> SentenceTokenize(string text)
    {
        if (string.IsNullOrEmpty(text)) return new List<string>();

        string[] parts = SentenceSplitRegex().Split(text);
        var result = new List<string>(parts.Length);
        for (int i = 0; i < parts.Length; i++)
        {
            if (i == parts.Length - 1 && string.IsNullOrEmpty(parts[i]))
            {
                break;
            }
            result.Add(parts[i]);
        }
        return result;
    }

    /// <summary>
    /// Exact port of khmernltk.word_tokenize(text, return_tokens=True).
    /// </summary>
    public List<string> WordTokenize(string text)
    {
        if (string.IsNullOrEmpty(text)) return new List<string>();

        string cleaned = CleanupStr(text);
        if (string.IsNullOrEmpty(cleaned)) return new List<string>();

        var kccs = SegKcc(cleaned);
        if (kccs.Count == 0) return new List<string>();

        if (_model == null)
        {
            return kccs;
        }

        var features = CreateKccFeatures(kccs);
        byte[] pred = _model.Predict(features);

        var tokens = new List<string>(kccs.Count / 2 + 1);
        for (int i = 0; i < kccs.Count; i++)
        {
            if (pred[i] == 1 || i == 0)
            {
                tokens.Add(kccs[i]);
            }
            else
            {
                tokens[^1] += kccs[i];
            }
        }
        return tokens;
    }

    /// <summary>
    /// Exact port of khmernltk.word_tokenize(text, separator=separator, return_tokens=False).
    /// </summary>
    public string WordTokenizeToString(string text, string separator = "-")
    {
        var tokens = WordTokenize(text);
        string joined = string.Join(separator, tokens);
        return joined.Replace(separator + " " + separator, " ");
    }

    /// <summary>
    /// Cuts a paragraph into Khmer & non-Khmer tokens with exact character offsets in the original text
    /// (preserves exact Word document range indices even across newlines, double spaces, and ZWSP).
    /// </summary>
    public List<KhmerCutToken> WordTokenizeWithSpans(string text)
    {
        var result = new List<KhmerCutToken>();
        if (string.IsNullOrEmpty(text)) return result;

        // Process line-by-line / paragraph-by-paragraph so \r, \n, \u0007 table markers stay exact
        int lineStart = 0;
        while (lineStart < text.Length)
        {
            int lineEnd = lineStart;
            while (lineEnd < text.Length && text[lineEnd] != '\r' && text[lineEnd] != '\n' && text[lineEnd] != '\u0007')
            {
                lineEnd++;
            }

            if (lineEnd > lineStart)
            {
                string segment = text.Substring(lineStart, lineEnd - lineStart);
                TokenizeSegmentWithSpans(segment, lineStart, result);
            }

            lineStart = lineEnd + 1;
        }

        return result;
    }

    private void TokenizeSegmentWithSpans(string segment, int baseOffset, List<KhmerCutToken> output)
    {
        var tokens = WordTokenize(segment);
        int cursor = 0;

        foreach (string tok in tokens)
        {
            if (string.IsNullOrEmpty(tok)) continue;

            // Advance cursor past any leading whitespace/ZWSP if tok itself is not whitespace
            if (!string.IsNullOrWhiteSpace(tok))
            {
                while (cursor < segment.Length && (char.IsWhiteSpace(segment[cursor]) || KhmerUnicode.IsZeroWidth(segment[cursor])))
                {
                    cursor++;
                }
            }

            int found = segment.IndexOf(tok, cursor, StringComparison.Ordinal);
            if (found >= 0)
            {
                bool isKhmer = KhmerUnicode.ContainsKhmer(tok) && ContainsKhmerLetter(tok);
                output.Add(new KhmerCutToken(tok, baseOffset + found, tok.Length, isKhmer));
                cursor = found + tok.Length;
            }
            else if (TryMatchIgnoringZwsp(segment, cursor, tok, out int matchStart, out int matchLen))
            {
                string originalSlice = segment.Substring(matchStart, matchLen);
                bool isKhmer = KhmerUnicode.ContainsKhmer(originalSlice) && ContainsKhmerLetter(originalSlice);
                output.Add(new KhmerCutToken(originalSlice, baseOffset + matchStart, matchLen, isKhmer));
                cursor = matchStart + matchLen;
            }
        }
    }

    private static bool TryMatchIgnoringZwsp(string source, int startFrom, string token, out int matchStart, out int matchLen)
    {
        matchStart = -1;
        matchLen = 0;
        if (string.IsNullOrEmpty(token)) return false;

        for (int i = startFrom; i < source.Length; i++)
        {
            if (KhmerUnicode.IsZeroWidth(source[i])) continue;
            if (source[i] != token[0]) continue;

            int sIdx = i;
            int tIdx = 0;
            while (sIdx < source.Length && tIdx < token.Length)
            {
                if (KhmerUnicode.IsZeroWidth(source[sIdx]))
                {
                    sIdx++;
                    continue;
                }
                if (source[sIdx] != token[tIdx]) break;
                sIdx++;
                tIdx++;
            }

            if (tIdx == token.Length)
            {
                matchStart = i;
                matchLen = sIdx - i;
                return true;
            }
        }

        return false;
    }

    private static bool ContainsKhmerLetter(string s)
    {
        foreach (char c in s)
        {
            if (KhmerUnicode.IsKhmerLetterOrMark(c)) return true;
        }
        return false;
    }

    // --- Exact khmer-nltk KCC & Feature Extraction ---

    internal static string CleanupStr(string text)
    {
        text = text.Trim(Zwsp).Trim();
        text = text.Replace("  ", " ");
        text = text.Replace(" ", "\u200B \u200B");
        text = text.Replace("\u200B\u200B", "\u200B");
        text = text.Replace("\u200B\u200B", "\u200B");
        text = text.Replace("\u2028", "");
        text = text.Replace("\u200A", "");
        text = text.Trim().Replace("\n", "").Replace("\r", "").Replace("  ", " ");
        return text;
    }

    internal static List<string> SegKcc(string strSentence)
    {
        var segs = new List<string>();
        var cur = new StringBuilder();

        string[] parts = strSentence.Split(Zwsp);
        foreach (string word in parts)
        {
            for (int i = 0; i < word.Length; i++)
            {
                char c = word[i];
                cur.Append(c);
                bool hasNext = i + 1 < word.Length;
                char next = hasNext ? word[i + 1] : '\0';

                // Cluster non-Khmer chars together
                if (!IsKhmerChar(c) && hasNext && next != ' ' && !IsKhmerChar(next))
                {
                    continue;
                }

                // Cluster digits together
                if (KhNumberSet.Contains(c) && hasNext && KhNumberSet.Contains(next))
                {
                    continue;
                }

                if (!IsKhmerChar(c) || !hasNext || next == ' ')
                {
                    segs.Add(cur.ToString());
                    cur.Clear();
                }
                else if (IsStartOfKcc(next) && !KhSubSet.Contains(c))
                {
                    segs.Add(cur.ToString());
                    cur.Clear();
                }
            }
        }

        if (cur.Length > 0)
        {
            segs.Add(cur.ToString());
        }

        return segs;
    }

    private static bool IsKhmerChar(char ch) =>
        (ch >= '\u1780' && ch <= '\u17FF') || KhSymSet.Contains(ch) || KhLunarSet.Contains(ch);

    private static bool IsStartOfKcc(char ch)
    {
        if (IsKhmerChar(ch))
        {
            return KhConstSet.Contains(ch) || KhSymSet.Contains(ch) || KhNumberSet.Contains(ch) || KhLunarSet.Contains(ch);
        }
        return true;
    }

    private static string GetType(char ch)
    {
        if (EnSet.Contains(char.ToLowerInvariant(ch))) return "NS";
        if (KhConstSet.Contains(ch)) return "C";
        if (KhVowelSet.Contains(ch)) return "W";
        if (KhNumberSet.Contains(ch)) return "NS";
        if (KhSubSet.Contains(ch)) return "S";
        if (KhDiacSet.Contains(ch)) return "D";
        return "NS";
    }

    private static bool IsNoSpace(string kcc) => GetType(kcc[0]) == "NS";

    private static string KccType(string kcc) => kcc.Length == 1 ? GetType(kcc[0]) : "K" + kcc.Length;

    internal static List<List<string>> CreateKccFeatures(List<string> kccs)
    {
        int n = kccs.Count;
        var all = new List<List<string>>(n);

        for (int i = 0; i < n; i++)
        {
            string k0 = kccs[i];
            var f = new List<string>(28)
            {
                "kcc:" + k0,
                "t:" + KccType(k0)
            };
            if (IsNoSpace(k0)) f.Add("ns");

            if (i >= 1)
            {
                string km1 = kccs[i - 1];
                f.Add("kcc[-1]:" + km1);
                f.Add("kcc[-1]t:" + KccType(km1));
                f.Add("kcc[-1:0]:" + km1 + k0);
                if (IsNoSpace(km1)) f.Add("ns-1");
            }
            else
            {
                f.Add("BOS");
            }

            if (i >= 2)
            {
                string km2 = kccs[i - 2];
                string km1 = kccs[i - 1];
                f.Add("kcc[-2]:" + km2);
                f.Add("kcc[-2]t:" + KccType(km2));
                f.Add("kcc[-2:-1]:" + km2 + km1);
                f.Add("kcc[-2:0]:" + km2 + km1 + k0);
            }

            if (i >= 3)
            {
                string km3 = kccs[i - 3];
                string km2 = kccs[i - 2];
                string km1 = kccs[i - 1];
                f.Add("kcc[-3]:" + km3);
                f.Add("kcc[-3]t:" + KccType(km3));
                f.Add("kcc[-3:0]:" + km3 + km2 + km1 + k0);
                f.Add("kcc[-3:-1]:" + km3 + km2 + km1);
                f.Add("kcc[-3:-2]:" + km3 + km2);
            }

            if (i < n - 1)
            {
                string kp1 = kccs[i + 1];
                f.Add("kcc[+1]:" + kp1);
                f.Add("kcc[+1]t:" + KccType(kp1));
                f.Add("kcc[+1:0]:" + k0 + kp1);
                if (IsNoSpace(kp1)) f.Add("ns+1");
            }
            else
            {
                f.Add("EOS");
            }

            if (i < n - 2)
            {
                string kp1 = kccs[i + 1];
                string kp2 = kccs[i + 2];
                f.Add("kcc[+2]:" + kp2);
                f.Add("kcc[+2]t:" + KccType(kp2));
                f.Add("kcc[+1:+2]:" + kp1 + kp2);
                f.Add("kcc[0:+2]:" + k0 + kp1 + kp2);
                if (IsNoSpace(kp2)) f.Add("ns+2");
            }

            if (i < n - 3)
            {
                string kp1 = kccs[i + 1];
                string kp2 = kccs[i + 2];
                string kp3 = kccs[i + 3];
                f.Add("kcc[+3]:" + kp3);
                f.Add("kcc[+3]t:" + KccType(kp3));
                f.Add("kcc[+2:+3]:" + kp2 + kp3);
                f.Add("kcc[+1:+3]:" + kp1 + kp2 + kp3);
                f.Add("kcc[0:+3]:" + k0 + kp1 + kp2 + kp3);
            }

            all.Add(f);
        }

        return all;
    }

    [GeneratedRegex(@"(?<=[◌៓។៕៖ៗ៘៙៚៛ៜ៝\?!])\s*")]
    private static partial Regex SentenceSplitRegex();
}
