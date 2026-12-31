using System.IO.Compression;
using System.Text;

namespace KhmerProofing.Core.Tokenization;

/// <summary>
/// Pure C# linear-chain 2-state ("0" = continue word, "1" = start new word) CRF Viterbi decoder
/// compatible with VietHoang1512/khmer-nltk's trained CRFSuite model (sklearn_crf_ner_10000.sav).
/// Loads in ~50 ms from a compact gzipped binary file (khmercut_crf.bin.gz) with zero Python dependency.
/// </summary>
public sealed class KhmerCutCrfModel
{
    private const string Magic = "KCUT";
    private const int FormatVersion = 1;

    private readonly float[,] _transitions; // [prevLabel, nextLabel], 0="0", 1="1"
    private readonly Dictionary<string, (float W0, float W1)> _stateWeights;

    public int FeatureCount => _stateWeights.Count;

    public KhmerCutCrfModel(float[,] transitions, Dictionary<string, (float W0, float W1)> stateWeights)
    {
        _transitions = transitions;
        _stateWeights = stateWeights;
    }

    public static KhmerCutCrfModel LoadFromCompactFile(string gzPath)
    {
        using var fs = File.OpenRead(gzPath);
        using var gz = new GZipStream(fs, CompressionMode.Decompress);
        using var br = new BinaryReader(gz, Encoding.UTF8);

        string magic = Encoding.ASCII.GetString(br.ReadBytes(4));
        if (magic != Magic)
        {
            throw new InvalidDataException($"Invalid KhmerCut CRF model magic: '{magic}'.");
        }

        int version = br.ReadInt32();
        if (version != FormatVersion)
        {
            throw new InvalidDataException($"Unsupported KhmerCut CRF model version: {version}.");
        }

        var trans = new float[2, 2];
        trans[0, 0] = br.ReadSingle();
        trans[0, 1] = br.ReadSingle();
        trans[1, 0] = br.ReadSingle();
        trans[1, 1] = br.ReadSingle();

        int count = br.ReadInt32();
        var weights = new Dictionary<string, (float W0, float W1)>(count, StringComparer.Ordinal);
        for (int i = 0; i < count; i++)
        {
            string attr = br.ReadString();
            float w0 = br.ReadSingle();
            float w1 = br.ReadSingle();
            weights[attr] = (w0, w1);
        }

        return new KhmerCutCrfModel(trans, weights);
    }

    /// <summary>
    /// Converts a raw khmer-nltk CRFSuite pickle (.sav containing embedded lCRF FOMC binary)
    /// into the compact gzipped KCUT binary format used by KhmerCut.
    /// </summary>
    public static int ExportFromCrfSuiteSav(string savPath, string outGzPath)
    {
        byte[] data = File.ReadAllBytes(savPath);
        int baseOff = -1;
        int searchLimit = Math.Min(4096, data.Length - 4);
        for (int i = 0; i < searchLimit; i++)
        {
            if (data[i] == 0x6C && data[i + 1] == 0x43 && data[i + 2] == 0x52 && data[i + 3] == 0x46)
            {
                baseOff = i;
                break;
            }
        }

        if (baseOff < 0)
        {
            throw new InvalidDataException("Embedded CRFSuite 'lCRF' header not found in .sav file.");
        }

        int offFeat = (int)BitConverter.ToUInt32(data, baseOff + 28);
        int offLabels = (int)BitConverter.ToUInt32(data, baseOff + 32);
        int offAttrs = (int)BitConverter.ToUInt32(data, baseOff + 36);

        string[] labels = ReadCqdb(data, baseOff + offLabels);
        string[] attrs = ReadCqdb(data, baseOff + offAttrs);

        int idx0 = Array.IndexOf(labels, "0");
        int idx1 = Array.IndexOf(labels, "1");
        if (idx0 < 0 || idx1 < 0)
        {
            throw new InvalidDataException($"Unexpected CRF labels: {string.Join(", ", labels)}");
        }

        int featNum = (int)BitConverter.ToUInt32(data, baseOff + offFeat + 8);
        var trans = new float[2, 2];
        var w0 = new float[attrs.Length];
        var w1 = new float[attrs.Length];
        var hasAttr = new bool[attrs.Length];

        for (int i = 0; i < featNum; i++)
        {
            int o = baseOff + offFeat + 12 + i * 20;
            uint type = BitConverter.ToUInt32(data, o);
            int src = (int)BitConverter.ToUInt32(data, o + 4);
            int dst = (int)BitConverter.ToUInt32(data, o + 8);
            float weight = (float)BitConverter.ToDouble(data, o + 12);

            if (type == 0) // FT_STATE
            {
                hasAttr[src] = true;
                if (dst == idx0) w0[src] += weight;
                else if (dst == idx1) w1[src] += weight;
            }
            else if (type == 1) // FT_TRANS
            {
                int s = src == idx0 ? 0 : 1;
                int d = dst == idx0 ? 0 : 1;
                trans[s, d] += weight;
            }
        }

        int activeCount = 0;
        for (int i = 0; i < attrs.Length; i++)
        {
            if (hasAttr[i]) activeCount++;
        }

        string? dir = Path.GetDirectoryName(outGzPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        using var fs = File.Create(outGzPath);
        using var gz = new GZipStream(fs, CompressionLevel.Optimal);
        using var bw = new BinaryWriter(gz, Encoding.UTF8);

        bw.Write(Encoding.ASCII.GetBytes(Magic));
        bw.Write(FormatVersion);
        bw.Write(trans[0, 0]);
        bw.Write(trans[0, 1]);
        bw.Write(trans[1, 0]);
        bw.Write(trans[1, 1]);
        bw.Write(activeCount);

        for (int i = 0; i < attrs.Length; i++)
        {
            if (!hasAttr[i]) continue;
            bw.Write(attrs[i]);
            bw.Write(w0[i]);
            bw.Write(w1[i]);
        }

        return activeCount;
    }

    /// <summary>
    /// Runs exact Viterbi decoding over a sequence of KCC feature lists, returning 0 (continue) or 1 (start word) per KCC.
    /// </summary>
    public byte[] Predict(IReadOnlyList<List<string>> sequenceFeatures)
    {
        int n = sequenceFeatures.Count;
        if (n == 0) return Array.Empty<byte>();

        var backPtr = new byte[n, 2];
        float prev0 = 0f;
        float prev1 = 0f;

        float t00 = _transitions[0, 0];
        float t01 = _transitions[0, 1];
        float t10 = _transitions[1, 0];
        float t11 = _transitions[1, 1];

        for (int t = 0; t < n; t++)
        {
            float emit0 = 0f;
            float emit1 = 0f;
            var feats = sequenceFeatures[t];
            for (int f = 0; f < feats.Count; f++)
            {
                if (_stateWeights.TryGetValue(feats[f], out var w))
                {
                    emit0 += w.W0;
                    emit1 += w.W1;
                }
            }

            if (t == 0)
            {
                prev0 = emit0;
                prev1 = emit1;
            }
            else
            {
                float from0To0 = prev0 + t00;
                float from1To0 = prev1 + t10;
                float cur0;
                if (from0To0 >= from1To0)
                {
                    cur0 = from0To0 + emit0;
                    backPtr[t, 0] = 0;
                }
                else
                {
                    cur0 = from1To0 + emit0;
                    backPtr[t, 0] = 1;
                }

                float from0To1 = prev0 + t01;
                float from1To1 = prev1 + t11;
                float cur1;
                if (from0To1 >= from1To1)
                {
                    cur1 = from0To1 + emit1;
                    backPtr[t, 1] = 0;
                }
                else
                {
                    cur1 = from1To1 + emit1;
                    backPtr[t, 1] = 1;
                }

                prev0 = cur0;
                prev1 = cur1;
            }
        }

        var path = new byte[n];
        byte best = prev1 > prev0 ? (byte)1 : (byte)0;
        path[n - 1] = best;
        for (int t = n - 1; t > 0; t--)
        {
            best = backPtr[t, best];
            path[t - 1] = best;
        }

        return path;
    }

    private static string[] ReadCqdb(byte[] data, int cqdbOff)
    {
        string magic = Encoding.ASCII.GetString(data, cqdbOff, 4);
        if (magic != "CQDB")
        {
            throw new InvalidDataException($"Expected CQDB chunk, got '{magic}'.");
        }

        int num = (int)BitConverter.ToUInt32(data, cqdbOff + 16);
        int brefOff = (int)BitConverter.ToUInt32(data, cqdbOff + 20);
        var result = new string[num];

        for (int i = 0; i < num; i++)
        {
            int strOff = (int)BitConverter.ToUInt32(data, cqdbOff + brefOff + i * 4);
            // CQDB record layout: uint32 id, uint32 strLen (including NUL), byte[strLen] utf8z
            int strLen = (int)BitConverter.ToUInt32(data, cqdbOff + strOff + 4);
            int actualLen = strLen > 0 && data[cqdbOff + strOff + 8 + strLen - 1] == 0
                ? strLen - 1
                : strLen;
            result[i] = Encoding.UTF8.GetString(data, cqdbOff + strOff + 8, actualLen);
        }

        return result;
    }
}
