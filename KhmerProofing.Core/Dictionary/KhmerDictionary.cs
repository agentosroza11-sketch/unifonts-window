using System.Text;
using KhmerProofing.Core.Normalization;

namespace KhmerProofing.Core.Dictionary;

/// <summary>
/// Loads Khmer dictionaries from CSV (RAC-Khmer-Dict-2022 compatible), TSV, or plain word-per-line TXT,
/// plus includes a built-in open-licensed core Khmer vocabulary seed for offline instant readiness.
/// </summary>
public static class KhmerDictionaryLoader
{
    public static List<DictEntry> LoadFromFile(string path, DictEntrySource source = DictEntrySource.Base)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Dictionary file not found.", path);
        }

        string ext = Path.GetExtension(path).ToLowerInvariant();
        return ext == ".csv"
            ? LoadFromCsvStream(File.OpenRead(path), source)
            : LoadFromPlainTextStream(File.OpenRead(path), source);
    }

    public static List<DictEntry> LoadFromCsvStream(Stream stream, DictEntrySource source = DictEntrySource.Base)
    {
        var entries = new List<DictEntry>();
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

        var headers = ReadCsvRecord(reader);
        if (headers == null || headers.Count == 0)
        {
            return entries;
        }

        // Detect Royal Academy of Cambodia (RAC-Khmer-Dict-2022.csv) schema:
        // t_id,t_level,t_ref,t_main,t_subscrip,t_subword,t_pron,t_source,t_poly,t_pos,t_exp,t_exam,t_notes,t_remark
        int racMainCol = FindColumn(headers, "t_main");
        int racSubwordCol = FindColumn(headers, "t_subword");
        if (racMainCol >= 0)
        {
            int racPronCol = FindColumn(headers, "t_pron", "pro");
            int racPosCol = FindColumn(headers, "t_pos", "pos");
            int racExpCol = FindColumn(headers, "t_exp", "definition");
            int racExamCol = FindColumn(headers, "t_exam", "example");
            int racPolyCol = FindColumn(headers, "t_poly");

            int lastEntryIdx = -1;
            List<string>? row;
            while ((row = ReadCsvRecord(reader)) != null)
            {
                if (row.Count == 0) continue;

                string subword = racSubwordCol >= 0 && racSubwordCol < row.Count ? row[racSubwordCol].Trim() : string.Empty;
                string mainWord = racMainCol < row.Count ? row[racMainCol].Trim() : string.Empty;
                string pron = racPronCol >= 0 && racPronCol < row.Count ? row[racPronCol].Trim() : string.Empty;
                string pos = racPosCol >= 0 && racPosCol < row.Count ? row[racPosCol].Trim() : string.Empty;
                string exp = racExpCol >= 0 && racExpCol < row.Count ? row[racExpCol].Trim() : string.Empty;
                string exam = racExamCol >= 0 && racExamCol < row.Count ? row[racExamCol].Trim() : string.Empty;
                string poly = racPolyCol >= 0 && racPolyCol < row.Count ? row[racPolyCol].Trim() : string.Empty;

                string senseText = string.IsNullOrEmpty(exam) ? exp : $"{exp} {exam}".Trim();
                if (!string.IsNullOrEmpty(poly)) senseText = $"{poly} {senseText}".Trim();

                string rawWord = !string.IsNullOrEmpty(subword) ? subword : mainWord;
                if (string.IsNullOrEmpty(rawWord))
                {
                    // Continuation sense row (២), ៣), etc.): append definition onto previous RAC entry so zero data is lost
                    if (lastEntryIdx >= 0 && !string.IsNullOrEmpty(senseText))
                    {
                        var prev = entries[lastEntryIdx];
                        string mergedDef = string.IsNullOrEmpty(prev.Definition)
                            ? senseText
                            : $"{prev.Definition} | {senseText}";
                        entries[lastEntryIdx] = prev with { Definition = mergedDef };
                    }
                    continue;
                }

                string word = CleanRacHeadword(rawWord);
                if (string.IsNullOrEmpty(word)) continue;

                string norm = KhmerNormalizer.NormalizeForLookup(word);
                if (string.IsNullOrEmpty(norm)) continue;

                int defaultFreq = string.IsNullOrEmpty(subword) ? 200 : 120;
                entries.Add(new DictEntry(word, norm, pos, pron, senseText, defaultFreq, source));
                lastEntryIdx = entries.Count - 1;
            }

            return entries;
        }

        // Standard generic CSV schema (word, pos, pro/pronunciation, definition, frequency)
        int wordCol = FindColumn(headers, "word", "khmer", "headword", "entry");
        int posCol = FindColumn(headers, "pos", "part_of_speech", "type");
        int pronCol = FindColumn(headers, "pro", "pronunciation", "phonetic", "ipa");
        int defCol = FindColumn(headers, "definition", "meaning", "gloss", "description");
        int freqCol = FindColumn(headers, "frequency", "freq", "count");

        // If header looks like a Khmer word rather than column names, treat line 1 as data
        if (wordCol < 0)
        {
            wordCol = 0;
            TryAddCsvRow(headers, wordCol, posCol, pronCol, defCol, freqCol, source, entries);
        }

        List<string>? fields;
        while ((fields = ReadCsvRecord(reader)) != null)
        {
            if (fields.Count == 0) continue;
            TryAddCsvRow(fields, wordCol, posCol, pronCol, defCol, freqCol, source, entries);
        }

        return entries;
    }

    private static string CleanRacHeadword(string raw)
    {
        // Strip trailing numbering/punctuation markers if any while preserving valid Khmer headwords
        string trimmed = raw.Trim();
        int parenIdx = trimmed.IndexOf('(');
        if (parenIdx > 0)
        {
            trimmed = trimmed[..parenIdx].Trim();
        }
        return trimmed;
    }

    /// <summary>
    /// RFC-4180 compliant streaming CSV record reader supporting quoted fields with embedded newlines and commas.
    /// </summary>
    private static List<string>? ReadCsvRecord(StreamReader reader)
    {
        string? firstLine = reader.ReadLine();
        if (firstLine == null) return null;

        var fields = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;
        string? line = firstLine;

        while (line != null)
        {
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            current.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
                else
                {
                    if (c == '"')
                    {
                        inQuotes = true;
                    }
                    else if (c == ',')
                    {
                        fields.Add(current.ToString());
                        current.Clear();
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
            }

            if (!inQuotes)
            {
                fields.Add(current.ToString());
                return fields;
            }

            // Inside a multi-line quoted field: append newline and continue reading next line
            current.Append('\n');
            line = reader.ReadLine();
        }

        fields.Add(current.ToString());
        return fields;
    }

    public static List<DictEntry> LoadFromPlainTextStream(Stream stream, DictEntrySource source = DictEntrySource.Base)
    {
        var entries = new List<DictEntry>();
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            line = line.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#')) continue;

            // Support tab-separated: word<TAB>freq<TAB>pos<TAB>definition
            string[] parts = line.Split('\t');
            string word = parts[0].Trim();
            if (string.IsNullOrEmpty(word)) continue;

            int freq = parts.Length > 1 && int.TryParse(parts[1].Trim(), out int f) ? f : 100;
            string pos = parts.Length > 2 ? parts[2].Trim() : string.Empty;
            string def = parts.Length > 3 ? parts[3].Trim() : string.Empty;
            string norm = KhmerNormalizer.NormalizeForLookup(word);
            if (!string.IsNullOrEmpty(norm))
            {
                entries.Add(new DictEntry(word, norm, pos, string.Empty, def, freq, source));
            }
        }
        return entries;
    }

    public static void ExportToCsv(string path, IEnumerable<DictEntry> entries)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        using var writer = new StreamWriter(path, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        writer.WriteLine("word,pos,pronunciation,definition,frequency");
        foreach (var e in entries)
        {
            if (e.IsDeleted) continue;
            writer.WriteLine(string.Join(",",
                EscapeCsv(e.Word),
                EscapeCsv(e.Pos),
                EscapeCsv(e.Pronunciation),
                EscapeCsv(e.Definition),
                e.Frequency.ToString()));
        }
    }

    /// <summary>
    /// Built-in open-licensed high-frequency Khmer vocabulary seed so the engine works immediately
    /// offline and in automated tests without requiring external dataset downloads.
    /// </summary>
    public static List<DictEntry> CreateBuiltInSeedEntries()
    {
        (string Word, string Pos, int Freq, string Def)[] seed =
        [
            // Pronouns & common particles
            ("ខ្ញុំ", "pron", 9500, "I / me"),
            ("អ្នក", "pron", 8800, "you / person"),
            ("យើង", "pron", 8500, "we / us"),
            ("គាត់", "pron", 8000, "he / she (polite)"),
            ("គេ", "pron", 7800, "they / someone"),
            ("ពួកគេ", "pron", 7200, "they"),
            ("ពួកយើង", "pron", 7000, "we all"),
            ("លោក", "n", 7600, "Mr. / sir / world"),
            ("លោកស្រី", "n", 6500, "Mrs. / madam"),
            ("កញ្ញា", "n", 6000, "Miss / September"),
            ("សួស្តី", "intj", 9000, "hello"),
            ("ជម្រាបសួរ", "intj", 8500, "formal hello"),
            ("ជម្រាបលា", "intj", 7000, "formal goodbye"),
            ("អរគុណ", "v", 9200, "thank you"),
            ("សូមអរគុណ", "intj", 8600, "please thank you"),
            ("សូមទោស", "intj", 8000, "sorry / excuse me"),
            ("បាទ", "part", 8800, "yes (male)"),
            ("ចាស", "part", 8800, "yes (female)"),
            ("ទេ", "part", 9000, "no / not"),
            ("មិន", "adv", 9400, "not"),
            ("មិនមែន", "adv", 7600, "not (copula)"),
            ("និង", "conj", 9600, "and / with"),
            ("នឹង", "aux", 9100, "will / future marker"),
            ("ឬ", "conj", 8400, "or"),
            ("ប៉ុន្តែ", "conj", 8200, "but / however"),
            ("ពីព្រោះ", "conj", 7500, "because"),
            ("ដោយសារ", "conj", 7400, "because of"),
            ("ដូច្នេះ", "conj", 7200, "therefore"),
            ("ដែល", "pron", 9500, "that / which / who"),
            ("ដែរ", "adv", 8200, "also / too"),
            ("នៅ", "v", 9400, "at / in / stay"),
            ("ក្នុង", "prep", 9300, "inside / in"),
            ("លើ", "prep", 8600, "on / above"),
            ("ក្រោម", "prep", 7500, "under / below"),
            ("ពី", "prep", 9000, "from"),
            ("ទៅ", "v", 9200, "go / to"),
            ("មក", "v", 9100, "come"),
            ("បាន", "v", 9500, "get / can / past marker"),
            ("មាន", "v", 9600, "have / exist"),
            ("ជា", "v", 9700, "be / is"),
            ("គឺ", "v", 9000, "is / namely"),
            ("ធ្វើ", "v", 9100, "do / make"),
            ("ធ្វើការ", "v", 8000, "work"),
            ("ប្រើ", "v", 8400, "use"),
            ("ប្រើប្រាស់", "v", 8100, "utilize / use"),
            ("សរសេរ", "v", 8300, "write"),
            ("អាន", "v", 8100, "read"),
            ("ពិនិត្យ", "v", 8000, "check / inspect"),
            ("កែប្រែ", "v", 7600, "edit / modify"),
            ("រក្សាទុក", "v", 7800, "save / preserve"),
            ("បន្ថែម", "v", 7700, "add"),
            ("លុប", "v", 7500, "delete"),
            ("ជំនួស", "v", 7300, "replace"),
            ("ស្វែងរក", "v", 7900, "search"),
            ("បង្កើត", "v", 7800, "create"),
            ("បង្ហាញ", "v", 7600, "show / display"),
            ("ជ្រើសរើស", "v", 7700, "select / choose"),
            ("រៀន", "v", 8200, "study / learn"),
            ("ស្រឡាញ់", "v", 8300, "love"),
            ("ចូលចិត្ត", "v", 8000, "like"),
            ("ចង់", "v", 8500, "want"),
            ("ត្រូវ", "v", 8900, "must / correct"),
            ("ត្រូវការ", "v", 8200, "need"),
            ("អាច", "aux", 8900, "can / may"),
            ("សូម", "v", 8700, "please / request"),
            ("ដឹង", "v", 8400, "know"),
            ("យល់", "v", 8000, "understand"),
            ("គិត", "v", 8100, "think"),
            ("និយាយ", "v", 8300, "speak / say"),
            ("ស្តាប់", "v", 7800, "listen"),
            ("មើល", "v", 8200, "look / watch"),
            ("ឃើញ", "v", 8200, "see"),
            ("ទិញ", "v", 7600, "buy"),
            ("លក់", "v", 7500, "sell"),
            ("ជួយ", "v", 8100, "help"),
            ("ផ្តល់", "v", 7800, "provide / give"),
            ("ទទួល", "v", 7800, "receive"),

            // Cambodia, formal office, document & language terms
            ("កម្ពុជា", "n", 9200, "Cambodia"),
            ("ប្រទេស", "n", 8800, "country"),
            ("ប្រទេសកម្ពុជា", "n", 8700, "Kingdom of Cambodia"),
            ("ព្រះរាជាណាចក្រកម្ពុជា", "n", 8600, "Kingdom of Cambodia (formal)"),
            ("ជាតិ", "n", 8500, "nation"),
            ("សាសនា", "n", 8300, "religion"),
            ("ព្រះមហាក្សត្រ", "n", 8400, "King"),
            ("រាជធានី", "n", 8100, "capital city"),
            ("ភ្នំពេញ", "n", 8800, "Phnom Penh"),
            ("រាជធានីភ្នំពេញ", "n", 8400, "Phnom Penh Capital"),
            ("ខេត្ត", "n", 8200, "province"),
            ("ស្រុក", "n", 7800, "district"),
            ("ឃុំ", "n", 7600, "commune"),
            ("ភូមិ", "n", 7700, "village"),
            ("ក្រសួង", "n", 8300, "ministry"),
            ("នាយកដ្ឋាន", "n", 7600, "department"),
            ("ការិយាល័យ", "n", 7700, "office"),
            ("ក្រុមហ៊ុន", "n", 8100, "company"),
            ("សាលារៀន", "n", 8000, "school"),
            ("សាកលវិទ្យាល័យ", "n", 7900, "university"),
            ("គ្រូបង្រៀន", "n", 7800, "teacher"),
            ("សិស្ស", "n", 8000, "student"),
            ("និស្សិត", "n", 7900, "university student"),
            ("ប្រជាជន", "n", 8100, "people / citizens"),
            ("មនុស្ស", "n", 8400, "human / person"),
            ("ស្ត្រី", "n", 8000, "woman"),
            ("បុរស", "n", 7700, "man"),
            ("កុមារ", "n", 7600, "child"),
            ("គ្រួសារ", "n", 8000, "family"),
            ("មិត្តភក្តិ", "n", 7700, "friend"),
            ("ខ្មែរ", "n", 9300, "Khmer"),
            ("ភាសា", "n", 8600, "language"),
            ("ភាសាខ្មែរ", "n", 9000, "Khmer language"),
            ("អក្សរ", "n", 8200, "letter / script"),
            ("អក្សរសាស្ត្រ", "n", 7600, "literature"),
            ("អក្ខរាវិរុទ្ធ", "n", 8100, "spelling / orthography"),
            ("វចនានុក្រម", "n", 8300, "dictionary"),
            ("ឯកសារ", "n", 8500, "document"),
            ("លិខិត", "n", 8000, "official letter"),
            ("របាយការណ៍", "n", 8100, "report"),
            ("កិច្ចសន្យា", "n", 7800, "contract"),
            ("សេចក្តី", "n", 7700, "statement / matter"),
            ("សេចក្តីជូនដំណឹង", "n", 7600, "announcement / notice"),
            ("ពាក្យ", "n", 8400, "word"),
            ("ប្រយោគ", "n", 7900, "sentence"),
            ("អត្ថបទ", "n", 8100, "article / text"),
            ("ទំព័រ", "n", 8000, "page"),
            ("ពុម្ពអក្សរ", "n", 8000, "font"),
            ("កុំព្យូទ័រ", "n", 8200, "computer"),
            ("កម្មវិធី", "n", 8300, "program / software"),
            ("ប្រព័ន្ធ", "n", 8100, "system"),
            ("បច្ចេកវិទ្យា", "n", 8000, "technology"),
            ("ព័ត៌មាន", "n", 8200, "information / news"),
            ("ទិន្នន័យ", "n", 7900, "data"),
            ("បញ្ហា", "n", 8300, "problem / issue"),
            ("បញ្ញា", "n", 7600, "wisdom / intelligence"),
            ("ដំណោះស្រាយ", "n", 7800, "solution"),
            ("ការងារ", "n", 8400, "work / job"),
            ("សេវាកម្ម", "n", 7900, "service"),
            ("គុណភាព", "n", 7800, "quality"),
            ("ប្រសិទ្ធភាព", "n", 7600, "efficiency"),
            ("អភិវឌ្ឍន៍", "n", 7900, "development"),
            ("សេដ្ឋកិច្ច", "n", 7800, "economy"),
            ("សង្គម", "n", 8000, "society"),
            ("វប្បធម៌", "n", 7900, "culture"),
            ("ប្រវត្តិសាស្ត្រ", "n", 7700, "history"),
            ("ច្បាប់", "n", 8000, "law"),
            ("សុខភាព", "n", 8000, "health"),
            ("អប់រំ", "n", 8000, "education"),

            // Time, calendar, adjectives & test words
            ("ថ្ងៃ", "n", 8800, "day / sun"),
            ("ថ្ងៃនេះ", "n", 8400, "today"),
            ("ថ្ងៃស្អែក", "n", 7800, "tomorrow"),
            ("ម្សិលមិញ", "n", 7500, "yesterday"),
            ("ខែ", "n", 8600, "month / moon"),
            ("ឆ្នាំ", "n", 8800, "year"),
            ("ម៉ោង", "n", 8200, "hour / time"),
            ("នាទី", "n", 7800, "minute"),
            ("ពេល", "n", 8600, "time"),
            ("ពេលវេលា", "n", 8100, "time / duration"),
            ("ល្អ", "adj", 8800, "good"),
            ("ថ្មី", "adj", 8400, "new"),
            ("ចាស់", "adj", 7800, "old"),
            ("ធំ", "adj", 8200, "big"),
            ("តូច", "adj", 8000, "small"),
            ("ច្រើន", "adj", 8500, "many / much"),
            ("តិច", "adj", 7700, "few / little"),
            ("សំខាន់", "adj", 8200, "important"),
            ("ងាយស្រួល", "adj", 7900, "easy"),
            ("ពិបាក", "adj", 7800, "difficult"),
            ("លឿន", "adj", 7700, "fast"),
            ("ត្រឹមត្រូវ", "adj", 8200, "correct / accurate"),
            ("ខុស", "adj", 8100, "wrong / incorrect"),
            ("ស្អាត", "adj", 7900, "clean / beautiful"),
            ("សប្បាយ", "adj", 7900, "happy"),
            ("សុខសប្បាយ", "adj", 7800, "well / happy"),
            ("កកូរ", "n", 6800, "Khmer traditional soup (Samlor Korko)"),
            ("កករ", "n", 6200, "sediment"),
            ("កកើត", "v", 6500, "originate / form"),
            ("កក់", "v", 6600, "book / reserve / wash hair"),
            ("កក់ក្តៅ", "adj", 7200, "warm"),
            ("គ្រូ", "n", 8000, "teacher / master"),
            ("ផ្ទះ", "n", 8300, "house"),
            ("ទឹក", "n", 8400, "water"),
            ("អាហារ", "n", 8000, "food"),
            ("ផ្លូវ", "n", 8000, "road / way"),
            ("ប្រាក់", "n", 8100, "money / silver"),
            ("ដុល្លារ", "n", 8000, "dollar"),
            ("រៀល", "n", 8100, "riel"),
            ("សកល", "adj", 7200, "universal"),
            ("ពុទ្ធសករាជ", "n", 7500, "Buddhist Era"),
            ("គ្រិស្តសករាជ", "n", 7400, "Christian Era"),
            ("ត្រូវនឹង", "v", 7600, "corresponds to")
        ];

        var list = new List<DictEntry>(seed.Length);
        foreach (var (word, pos, freq, def) in seed)
        {
            string norm = KhmerNormalizer.NormalizeForLookup(word);
            list.Add(new DictEntry(word, norm, pos, string.Empty, def, freq, DictEntrySource.Base));
        }
        return list;
    }

    private static void TryAddCsvRow(
        List<string> fields,
        int wordCol,
        int posCol,
        int pronCol,
        int defCol,
        int freqCol,
        DictEntrySource source,
        List<DictEntry> entries)
    {
        if (wordCol < 0 || wordCol >= fields.Count) return;
        string word = fields[wordCol].Trim();
        if (string.IsNullOrEmpty(word)) return;

        string norm = KhmerNormalizer.NormalizeForLookup(word);
        if (string.IsNullOrEmpty(norm)) return;

        string pos = posCol >= 0 && posCol < fields.Count ? fields[posCol].Trim() : string.Empty;
        string pron = pronCol >= 0 && pronCol < fields.Count ? fields[pronCol].Trim() : string.Empty;
        string def = defCol >= 0 && defCol < fields.Count ? fields[defCol].Trim() : string.Empty;
        int freq = freqCol >= 0 && freqCol < fields.Count && int.TryParse(fields[freqCol].Trim(), out int f) ? f : 100;

        entries.Add(new DictEntry(word, norm, pos, pron, def, freq, source));
    }

    private static int FindColumn(List<string> headers, params string[] names)
    {
        for (int i = 0; i < headers.Count; i++)
        {
            string h = headers[i].Trim().TrimStart('\uFEFF').ToLowerInvariant();
            foreach (string name in names)
            {
                if (h == name) return i;
            }
        }
        return -1;
    }

    private static List<string> ParseCsvLine(string line)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(c);
                }
            }
            else
            {
                if (c == '"')
                {
                    inQuotes = true;
                }
                else if (c == ',')
                {
                    result.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }
        }
        result.Add(current.ToString());
        return result;
    }

    private static string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
        return value;
    }
}
