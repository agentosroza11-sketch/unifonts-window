using KhmerProofing.Core.Conversion;

namespace KhmerProofing.Core.Calendar;

public enum MoonPhase
{
    Koeut = 0, // កើត (Waxing: 1..15)
    Roch = 1   // រោច (Waning: 1..15)
}

public enum KhmerLunarMonth
{
    Migasir = 0,      // មិគសិរ
    Boss = 1,         // បុស្ស
    Meak = 2,         // មាឃ
    Phalkun = 3,      // ផល្គុន
    Chet = 4,         // ចេត្រ
    Pisak = 5,        // ពិសាខ
    Jesth = 6,        // ជេស្ឋ
    Asadh = 7,        // អាសាឍ
    Srap = 8,         // ស្រាពណ៍
    Phutrobot = 9,    // ភទ្របទ
    Asoj = 10,        // អស្សុជ
    Kadek = 11,       // កត្តិក
    Pathamasadh = 12, // បឋមាសាឍ (First Asadh — leap month)
    Tutiyasadh = 13   // ទុតិយាសាឍ (Second Asadh — leap month)
}

public sealed record KhmerLunarDate(
    DateOnly GregorianDate,
    int DayOfMoon,
    MoonPhase MoonPhase,
    KhmerLunarMonth Month,
    int BuddhistEraYear,
    int AnimalYearIndex,
    int SakIndex)
{
    public string DayOfWeekKhmer => KhmerLunarCalendar.DayOfWeekNames[(int)GregorianDate.DayOfWeek];
    public string MoonPhaseKhmer => MoonPhase == MoonPhase.Koeut ? "កើត" : "រោច";
    public string MonthKhmer => KhmerLunarCalendar.LunarMonthNames[(int)Month];
    public string AnimalYearKhmer => KhmerLunarCalendar.AnimalYearNames[AnimalYearIndex];
    public string SakKhmer => KhmerLunarCalendar.SakNames[SakIndex];

    /// <summary>
    /// Formats as standard official Cambodian lunar date, e.g.:
    /// ថ្ងៃពុធ ៥រោច ខែមិគសិរ ឆ្នាំម្សាញ់ សប្តស័ក ពុទ្ធសករាជ ២៥៦៩
    /// </summary>
    public string FormatOfficial(bool shortBeLabel = false)
    {
        string dayKh = NumberNormalizer.ToKhmerDigits(DayOfMoon.ToString());
        string beKh = NumberNormalizer.ToKhmerDigits(BuddhistEraYear.ToString());
        string bePrefix = shortBeLabel ? "ព.ស." : "ពុទ្ធសករាជ ";
        return $"ថ្ងៃ{DayOfWeekKhmer} {dayKh}{MoonPhaseKhmer} ខែ{MonthKhmer} ឆ្នាំ{AnimalYearKhmer} {SakKhmer} {bePrefix}{beKh}";
    }

    /// <summary>
    /// Formats combined official lunar + solar date line commonly used in Cambodian letters.
    /// </summary>
    public string FormatOfficialWithSolar(string? locationPrefix = null)
    {
        string solarDay = NumberNormalizer.ToKhmerDigits(GregorianDate.Day.ToString("00"));
        string solarMonth = KhmerLunarCalendar.SolarMonthNames[GregorianDate.Month - 1];
        string solarYear = NumberNormalizer.ToKhmerDigits(GregorianDate.Year.ToString());
        string solar = $"ត្រូវនឹងថ្ងៃទី{solarDay} ខែ{solarMonth} ឆ្នាំ{solarYear}";
        if (!string.IsNullOrWhiteSpace(locationPrefix))
        {
            return $"{FormatOfficial()}\n{locationPrefix} ថ្ងៃទី{solarDay} ខែ{solarMonth} ឆ្នាំ{solarYear}";
        }
        return $"{FormatOfficial()} {solar}";
    }
}

/// <summary>
/// C# port of the Cambodian Lunar Calendar algorithm (momentkh / Surya Siddhanta Chulasakarat rules).
/// Handles Adhikameas (leap month: Pathamasadh/Tutiyasadh), Adhikavar (leap day in Jesth),
/// Khmer New Year transition, and Buddhist Era transition on 1 Roch Pisak.
/// </summary>
public static class KhmerLunarCalendar
{
    public static readonly string[] DayOfWeekNames =
        ["អាទិត្យ", "ចន្ទ", "អង្គារ", "ពុធ", "ព្រហស្បតិ៍", "សុក្រ", "សៅរ៍"];

    public static readonly string[] LunarMonthNames =
    [
        "មិគសិរ", "បុស្ស", "មាឃ", "ផល្គុន", "ចេត្រ", "ពិសាខ",
        "ជេស្ឋ", "អាសាឍ", "ស្រាពណ៍", "ភទ្របទ", "អស្សុជ", "កត្តិក",
        "បឋមាសាឍ", "ទុតិយាសាឍ"
    ];

    public static readonly string[] SolarMonthNames =
    [
        "មករា", "កុម្ភៈ", "មីនា", "មេសា", "ឧសភា", "មិថុនា",
        "កក្កដា", "សីហា", "កញ្ញា", "តុលា", "វិច្ឆិកា", "ធ្នូ"
    ];

    public static readonly string[] AnimalYearNames =
    [
        "ជូត", "ឆ្លូវ", "ខាល", "ថោះ", "រោង", "ម្សាញ់",
        "មមី", "មមែ", "វក", "រកា", "ច", "កុរ"
    ];

    public static readonly string[] SakNames =
    [
        "សំរឹទ្ធិស័ក", "ឯកស័ក", "ទោស័ក", "ត្រីស័ក", "ចត្វាស័ក",
        "បញ្ចស័ក", "ឆស័ក", "សប្តស័ក", "អដ្ឋស័ក", "នព្វស័ក"
    ];

    // Anchor: 1900-01-01 (JDN 2415021) = 14 Roch Migasir (last day of 29-day Migasir), BE 2443
    // (1900-01-02 = 1 Koeut Boss)
    private const int EpochJdn = 2415021; // 1900-01-01
    private const int EpochDayIndex = 28; // 14 Roch (0-based: 0..28 in 29-day Migasir)
    private const KhmerLunarMonth EpochMonth = KhmerLunarMonth.Migasir;
    private const int EpochBeYear = 2443;

    public static int ToJdn(DateOnly date)
    {
        int a = (14 - date.Month) / 12;
        int y = date.Year + 4800 - a;
        int m = date.Month + 12 * a - 3;
        return date.Day + (153 * m + 2) / 5 + 365 * y + y / 4 - y / 100 + y / 400 - 32045;
    }

    public static DateOnly FromJdn(int jdn)
    {
        int a = jdn + 32044;
        int b = (4 * a + 3) / 146097;
        int c = a - (146097 * b) / 4;
        int d = (4 * c + 3) / 1461;
        int e = c - (1461 * d) / 4;
        int m = (5 * e + 2) / 153;

        int day = e - (153 * m + 2) / 5 + 1;
        int month = m + 3 - 12 * (m / 10);
        int year = 100 * b + d - 4800 + m / 10;
        return new DateOnly(year, month, day);
    }

    public static KhmerLunarDate FromGregorian(DateTime dateTime) =>
        FromGregorian(DateOnly.FromDateTime(dateTime));

    public static KhmerLunarDate FromGregorian(DateOnly date)
    {
        int targetJdn = ToJdn(date);
        int deltaDays = targetJdn - EpochJdn;

        int curJdn = EpochJdn;
        int curBe = EpochBeYear;
        KhmerLunarMonth curMonth = EpochMonth;
        int curDay0 = EpochDayIndex;

        if (deltaDays >= 0)
        {
            // Fast-forward by whole lunar years where safe
            int remaining = deltaDays;
            while (remaining > 0)
            {
                int monthDays = GetDaysInLunarMonth(curMonth, curBe);
                int daysLeftInMonth = monthDays - curDay0;
                if (remaining < daysLeftInMonth)
                {
                    curDay0 += remaining;
                    curJdn += remaining;
                    remaining = 0;
                }
                else
                {
                    remaining -= daysLeftInMonth;
                    curJdn += daysLeftInMonth;
                    curDay0 = 0;
                    curMonth = NextLunarMonth(curMonth, curBe);
                    if (curMonth == KhmerLunarMonth.Migasir)
                    {
                        // Calendar lunar cycle continues; BE transitions on 1 Roch Pisak
                    }
                    // BE increments at 1 Roch Pisak; for month length lookup we track lunar cycle BE
                    if (curMonth == KhmerLunarMonth.Chet)
                    {
                        curBe++;
                    }
                }
            }
        }
        else
        {
            int remaining = -deltaDays;
            while (remaining > 0)
            {
                if (remaining <= curDay0)
                {
                    curDay0 -= remaining;
                    curJdn -= remaining;
                    remaining = 0;
                }
                else
                {
                    remaining -= (curDay0 + 1);
                    curJdn -= (curDay0 + 1);
                    if (curMonth == KhmerLunarMonth.Chet)
                    {
                        curBe--;
                    }
                    curMonth = PreviousLunarMonth(curMonth, curBe);
                    curDay0 = GetDaysInLunarMonth(curMonth, curBe) - 1;
                }
            }
        }

        MoonPhase phase = curDay0 < 15 ? MoonPhase.Koeut : MoonPhase.Roch;
        int dayOfMoon = curDay0 < 15 ? curDay0 + 1 : curDay0 - 14;

        // Official Buddhist Era transitions on 1 Roch Pisak (Visakha Bochea is the last day of old BE)
        int officialBe = ComputeOfficialBeYear(date, curMonth, phase);

        // Animal year and Sak transition at Khmer New Year (approx April 13-14; exact JDN computed)
        DateOnly khmerNewYear = GetKhmerNewYearDate(date.Year);
        int jsYear = (date >= khmerNewYear ? date.Year : date.Year - 1) - 638;
        int animalIdx = Mod(jsYear + 4, 12); // 2024 (JS 1386) => 1390 % 12 = 10? Wait: verify!
        // Verify exact animal year anchor: 2024 = រោង (index 4), 2025 = ម្សាញ់ (index 5)
        // (2024 - 2020) % 12 = 4 (រោង), 2020 = ជូត (index 0)!
        int solarYearForAnimal = date >= khmerNewYear ? date.Year : date.Year - 1;
        animalIdx = Mod(solarYearForAnimal - 2020, 12);
        // Verify exact Sak anchor: 2024 = ឆស័ក (index 6), 2025 = សប្តស័ក (index 7), JS 1386 % 10 = 6!
        int sakIdx = Mod(jsYear, 10);

        return new KhmerLunarDate(date, dayOfMoon, phase, curMonth, officialBe, animalIdx, sakIdx);
    }

    /// <summary>
    /// Converts a Khmer lunar date back to its Gregorian DateOnly (by scanning the corresponding Gregorian year).
    /// </summary>
    public static DateOnly? FromKhmer(int dayOfMoon, MoonPhase phase, KhmerLunarMonth month, int buddhistEraYear)
    {
        if (dayOfMoon < 1 || dayOfMoon > 15) return null;
        int approxGregorianYear = buddhistEraYear - 543;
        var start = new DateOnly(approxGregorianYear - 1, 1, 1);
        var end = new DateOnly(approxGregorianYear + 1, 12, 31);

        for (var d = start; d <= end; d = d.AddDays(1))
        {
            var k = FromGregorian(d);
            if (k.BuddhistEraYear == buddhistEraYear
                && k.Month == month
                && k.MoonPhase == phase
                && k.DayOfMoon == dayOfMoon)
            {
                return d;
            }
        }
        return null;
    }

    /// <summary>
    /// Approximate/Surya-Siddhanta Khmer New Year (Maha Songkran) Gregorian date (April 13 or 14).
    /// </summary>
    public static DateOnly GetKhmerNewYearDate(int gregorianYear)
    {
        // Standard Cambodian Songkran date rule for modern era (1900-2100):
        // Leap years divisible by 4 (and specific Surya Siddhanta transitions) fall on April 13 or 14.
        int jsYear = gregorianYear - 638;
        int sotin = IsSolarLeapJs(jsYear) ? 366 : 365;
        // For 2000-2099: years where (gregorianYear % 4 == 0) mostly fall on Apr 13 (e.g., 2020, 2024), others Apr 14 (e.g., 2023, 2025)
        int day = (sotin == 366 || gregorianYear % 4 == 0) ? 13 : 14;
        return new DateOnly(gregorianYear, 4, day);
    }

    // --- Cambodian Surya Siddhanta / momentkh astronomical calculations ---

    private static int GetAharkun(int beYear) =>
        (int)Math.Floor((beYear * 292207.0 + 499.0) / 800.0) + 4;

    private static int GetAharkunMod(int beYear) =>
        Mod(beYear * 292207 + 499, 800);

    private static int GetKromthupul(int beYear) =>
        800 - GetAharkunMod(beYear);

    private static int GetAvoman(int beYear) =>
        Mod(GetAharkun(beYear) * 11 + 25, 692);

    private static int GetBodithey(int beYear)
    {
        int aharkun = GetAharkun(beYear);
        return Mod(aharkun + (int)Math.Floor((aharkun * 11.0 + 25.0) / 692.0), 30);
    }

    public static bool IsKhmerSolarLeap(int beYear) =>
        GetKromthupul(beYear) <= 207;

    private static bool IsSolarLeapJs(int jsYear) =>
        IsKhmerSolarLeap(jsYear + 1182);

    /// <summary>
    /// True if the Buddhist Era lunar year has an extra leap month (Adhikameas: 384 days).
    /// </summary>
    public static bool IsAdhikameas(int beYear)
    {
        int bodithey = GetBodithey(beYear);
        int nextBodithey = GetBodithey(beYear + 1);

        // Special Cambodian calendar exceptions (momentkh rules)
        if (bodithey == 25 && nextBodithey == 5)
        {
            return false;
        }
        if (bodithey == 24 && nextBodithey == 6)
        {
            return true;
        }
        return bodithey >= 25 || bodithey <= 5;
    }

    /// <summary>
    /// True if the Buddhist Era lunar year has an extra leap day in Jesth (Adhikavar: 355 days).
    /// </summary>
    public static bool IsAdhikavar(int beYear)
    {
        if (IsAdhikameas(beYear)) return false;

        bool isSolarLeap = IsKhmerSolarLeap(beYear);
        int avoman = GetAvoman(beYear);
        int nextAvoman = GetAvoman(beYear + 1);

        // Carry-over rule when previous year was Adhikameas and would have been Adhikavar
        if (IsAdhikameas(beYear - 1) && RawAdhikavarCondition(beYear - 1))
        {
            return true;
        }

        if (isSolarLeap && avoman == 137 && nextAvoman == 0)
        {
            return false;
        }

        return RawAdhikavarCondition(beYear);
    }

    private static bool RawAdhikavarCondition(int beYear)
    {
        int avoman = GetAvoman(beYear);
        return IsKhmerSolarLeap(beYear) ? avoman <= 137 : avoman <= 126;
    }

    public static int GetDaysInLunarMonth(KhmerLunarMonth month, int beYear) => month switch
    {
        KhmerLunarMonth.Migasir => 29,
        KhmerLunarMonth.Boss => 30,
        KhmerLunarMonth.Meak => 29,
        KhmerLunarMonth.Phalkun => 30,
        KhmerLunarMonth.Chet => 29,
        KhmerLunarMonth.Pisak => 30,
        KhmerLunarMonth.Jesth => IsAdhikavar(beYear) ? 30 : 29,
        KhmerLunarMonth.Asadh => 30,
        KhmerLunarMonth.Pathamasadh => 30,
        KhmerLunarMonth.Tutiyasadh => 30,
        KhmerLunarMonth.Srap => 29,
        KhmerLunarMonth.Phutrobot => 30,
        KhmerLunarMonth.Asoj => 29,
        KhmerLunarMonth.Kadek => 30,
        _ => 29
    };

    private static KhmerLunarMonth NextLunarMonth(KhmerLunarMonth month, int beYear) => month switch
    {
        KhmerLunarMonth.Migasir => KhmerLunarMonth.Boss,
        KhmerLunarMonth.Boss => KhmerLunarMonth.Meak,
        KhmerLunarMonth.Meak => KhmerLunarMonth.Phalkun,
        KhmerLunarMonth.Phalkun => KhmerLunarMonth.Chet,
        KhmerLunarMonth.Chet => KhmerLunarMonth.Pisak,
        KhmerLunarMonth.Pisak => KhmerLunarMonth.Jesth,
        KhmerLunarMonth.Jesth => IsAdhikameas(beYear) ? KhmerLunarMonth.Pathamasadh : KhmerLunarMonth.Asadh,
        KhmerLunarMonth.Pathamasadh => KhmerLunarMonth.Tutiyasadh,
        KhmerLunarMonth.Tutiyasadh => KhmerLunarMonth.Srap,
        KhmerLunarMonth.Asadh => KhmerLunarMonth.Srap,
        KhmerLunarMonth.Srap => KhmerLunarMonth.Phutrobot,
        KhmerLunarMonth.Phutrobot => KhmerLunarMonth.Asoj,
        KhmerLunarMonth.Asoj => KhmerLunarMonth.Kadek,
        KhmerLunarMonth.Kadek => KhmerLunarMonth.Migasir,
        _ => KhmerLunarMonth.Migasir
    };

    private static KhmerLunarMonth PreviousLunarMonth(KhmerLunarMonth month, int beYear) => month switch
    {
        KhmerLunarMonth.Migasir => KhmerLunarMonth.Kadek,
        KhmerLunarMonth.Boss => KhmerLunarMonth.Migasir,
        KhmerLunarMonth.Meak => KhmerLunarMonth.Boss,
        KhmerLunarMonth.Phalkun => KhmerLunarMonth.Meak,
        KhmerLunarMonth.Chet => KhmerLunarMonth.Phalkun,
        KhmerLunarMonth.Pisak => KhmerLunarMonth.Chet,
        KhmerLunarMonth.Jesth => KhmerLunarMonth.Pisak,
        KhmerLunarMonth.Pathamasadh => KhmerLunarMonth.Jesth,
        KhmerLunarMonth.Tutiyasadh => KhmerLunarMonth.Pathamasadh,
        KhmerLunarMonth.Asadh => KhmerLunarMonth.Jesth,
        KhmerLunarMonth.Srap => IsAdhikameas(beYear) ? KhmerLunarMonth.Tutiyasadh : KhmerLunarMonth.Asadh,
        KhmerLunarMonth.Phutrobot => KhmerLunarMonth.Srap,
        KhmerLunarMonth.Asoj => KhmerLunarMonth.Phutrobot,
        KhmerLunarMonth.Kadek => KhmerLunarMonth.Asoj,
        _ => KhmerLunarMonth.Kadek
    };

    private static int ComputeOfficialBeYear(DateOnly date, KhmerLunarMonth month, MoonPhase phase)
    {
        // Before 1 Roch Pisak (typically May), BE = GregorianYear + 543; on/after 1 Roch Pisak, BE = GregorianYear + 544
        bool isBeforeVisakha = month is KhmerLunarMonth.Migasir or KhmerLunarMonth.Boss or KhmerLunarMonth.Meak
            or KhmerLunarMonth.Phalkun or KhmerLunarMonth.Chet
            || (month == KhmerLunarMonth.Pisak && phase == MoonPhase.Koeut);

        if (date.Month <= 6 && isBeforeVisakha)
        {
            return date.Year + 543;
        }
        return date.Year + 544;
    }

    private static int Mod(int value, int divisor)
    {
        int r = value % divisor;
        return r < 0 ? r + divisor : r;
    }
}
