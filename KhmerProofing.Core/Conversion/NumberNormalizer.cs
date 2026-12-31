using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace KhmerProofing.Core.Conversion;

/// <summary>
/// Converts between Arabic digits (0-9), Khmer digits (០-៩), and formal Khmer spelled-out number words
/// (for Cambodian contracts, receipts, and official letters).
/// </summary>
public static partial class NumberNormalizer
{
    private static readonly string[] Ones = ["សូន្យ", "មួយ", "ពីរ", "បី", "បួន", "ប្រាំ", "ប្រាំមួយ", "ប្រាំពីរ", "ប្រាំបី", "ប្រាំបួន"];
    private static readonly string[] Tens = ["", "ដប់", "ម្ភៃ", "សាមសិប", "សែសិប", "ហាសិប", "ហុកសិប", "ចិតសិប", "ប៉ែតសិប", "កៅសិប"];

    public static string ToKhmerDigits(string input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        var sb = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            if (c >= '0' && c <= '9')
            {
                sb.Append((char)('\u17E0' + (c - '0')));
            }
            else
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    public static string ToArabicDigits(string input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        var sb = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            if (c >= '\u17E0' && c <= '\u17E9')
            {
                sb.Append((char)('0' + (c - '\u17E0')));
            }
            else
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    public static bool HasMixedNumerals(string text)
    {
        bool hasArabic = false;
        bool hasKhmer = false;
        foreach (char c in text)
        {
            if (c >= '0' && c <= '9') hasArabic = true;
            else if (c >= '\u17E0' && c <= '\u17E9') hasKhmer = true;
            if (hasArabic && hasKhmer) return true;
        }
        return false;
    }

    /// <summary>
    /// Parses either Arabic or Khmer formatted numbers (e.g., "12,500", "១២,៥០០", "$150.50", "5000៛")
    /// and converts them into formal Khmer words.
    /// </summary>
    public static string ToKhmerWords(string numberText)
    {
        if (string.IsNullOrWhiteSpace(numberText)) return string.Empty;

        string trimmed = numberText.Trim();
        string? currencyUnit = null;
        string? subCurrencyUnit = null;

        if (trimmed.Contains('$') || trimmed.Contains("USD", StringComparison.OrdinalIgnoreCase))
        {
            currencyUnit = "ដុល្លារ";
            subCurrencyUnit = "សេន";
        }
        else if (trimmed.Contains('៛') || trimmed.Contains("KHR", StringComparison.OrdinalIgnoreCase))
        {
            currencyUnit = "រៀល";
        }

        string ascii = ToArabicDigits(trimmed);
        string cleaned = NonNumericCleanRegex().Replace(ascii, string.Empty);
        if (!decimal.TryParse(cleaned, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal value))
        {
            return numberText;
        }

        if (Math.Truncate(Math.Abs(value)) > long.MaxValue)
        {
            return numberText;
        }

        return ToKhmerWords(value, currencyUnit, subCurrencyUnit);
    }

    public static string ToKhmerWords(decimal value, string? currencyUnit = null, string? subCurrencyUnit = null)
    {
        bool negative = value < 0;
        value = Math.Abs(value);

        decimal truncated = Math.Truncate(value);
        if (truncated > long.MaxValue)
        {
            return (negative ? "-" : string.Empty) + value.ToString(CultureInfo.InvariantCulture);
        }

        long integerPart = (long)truncated;
        decimal fractional = value - integerPart;

        var sb = new StringBuilder();
        if (negative) sb.Append("ដក ");
        sb.Append(IntegerToKhmerWords(integerPart));

        if (!string.IsNullOrEmpty(currencyUnit))
        {
            sb.Append(currencyUnit);
            if (fractional > 0 && !string.IsNullOrEmpty(subCurrencyUnit))
            {
                int cents = (int)Math.Round(fractional * 100m, MidpointRounding.AwayFromZero);
                if (cents > 0)
                {
                    sb.Append(" និង");
                    sb.Append(IntegerToKhmerWords(cents));
                    sb.Append(subCurrencyUnit);
                }
            }
        }
        else if (fractional > 0)
        {
            string fracStr = fractional.ToString("0.##########", CultureInfo.InvariantCulture);
            int dot = fracStr.IndexOf('.');
            if (dot >= 0)
            {
                sb.Append("ក្បៀស");
                foreach (char d in fracStr[(dot + 1)..])
                {
                    if (d >= '0' && d <= '9')
                    {
                        sb.Append(Ones[d - '0']);
                    }
                }
            }
        }

        return sb.ToString();
    }

    public static string IntegerToKhmerWords(long number)
    {
        if (number == 0) return Ones[0];
        if (number == long.MinValue) return "ដក " + ToKhmerWords((decimal)long.MaxValue + 1m);
        if (number < 0) return "ដក " + IntegerToKhmerWords(-number);

        var sb = new StringBuilder();

        if (number >= 1_000_000_000)
        {
            long billions = number / 1_000_000_000;
            sb.Append(IntegerToKhmerWords(billions)).Append("ពាន់លាន");
            number %= 1_000_000_000;
        }
        if (number >= 1_000_000)
        {
            long millions = number / 1_000_000;
            sb.Append(IntegerToKhmerWords(millions)).Append("លាន");
            number %= 1_000_000;
        }
        if (number >= 100_000)
        {
            long hundredThousands = number / 100_000;
            sb.Append(Ones[hundredThousands]).Append("សែន");
            number %= 100_000;
        }
        if (number >= 10_000)
        {
            long tenThousands = number / 10_000;
            sb.Append(Ones[tenThousands]).Append("ម៉ឺន");
            number %= 10_000;
        }
        if (number >= 1_000)
        {
            long thousands = number / 1_000;
            sb.Append(Ones[thousands]).Append("ពាន់");
            number %= 1_000;
        }
        if (number >= 100)
        {
            long hundreds = number / 100;
            sb.Append(Ones[hundreds]).Append("រយ");
            number %= 100;
        }
        if (number >= 10)
        {
            long tens = number / 10;
            sb.Append(Tens[tens]);
            number %= 10;
        }
        if (number > 0)
        {
            sb.Append(Ones[number]);
        }

        return sb.ToString();
    }

    [GeneratedRegex(@"[^0-9\.\-]")]
    private static partial Regex NonNumericCleanRegex();
}
