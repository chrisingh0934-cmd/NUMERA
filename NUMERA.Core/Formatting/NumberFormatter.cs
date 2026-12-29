using System.Globalization;
using System.Text;
using Numera.Core.Models;

namespace Numera.Core.Formatting;

/// <summary>
/// Formats decimal values for NUMERA's main display, expression line, entry buffer and clipboard.
/// All formatting is culture-invariant: the decimal separator is "." and the grouping separator is ",".
/// </summary>
public static class NumberFormatter
{
    public const char MinusSign = '\u2212';
    public const decimal ScientificUpperThreshold = 1_000_000_000_000_000m;

    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    /// <summary>
    /// Formats a calculated value. Values at or above 1,000,000,000,000,000, or values whose
    /// magnitude is below 10^-precision, use scientific notation. Other values are rounded
    /// half away from zero to <paramref name="precision"/> fractional digits, with trailing zeros removed.
    /// Negative zero is always shown as "0".
    /// </summary>
    public static string Format(decimal value, int precision = DisplayPrecision.Default, bool useThousandsSeparator = true)
    {
        precision = DisplayPrecision.Normalize(precision);

        if (value == 0m)
        {
            return "0";
        }

        bool negative = value < 0m;
        decimal abs = negative ? -value : value;
        decimal lowerThreshold = 1m / Pow10(precision);
        bool useScientific = abs >= ScientificUpperThreshold || abs < lowerThreshold;

        if (useScientific)
        {
            return FormatScientific(negative, abs, precision);
        }

        decimal rounded = decimal.Round(value, precision, MidpointRounding.AwayFromZero);
        if (rounded == 0m)
        {
            return "0";
        }

        bool roundedNegative = rounded < 0m;
        decimal roundedAbs = roundedNegative ? -rounded : rounded;
        string text = roundedAbs.ToString("0." + new string('#', precision), Invariant);
        if (useThousandsSeparator)
        {
            text = AddGrouping(text);
        }

        return (roundedNegative ? MinusSign.ToString() : string.Empty) + text;
    }

    /// <summary>Formats a value for the clipboard as a culture-invariant number with an ASCII sign and no grouping.</summary>
    public static string FormatForClipboard(decimal value, int precision = DisplayPrecision.Default)
    {
        return Format(value, precision, useThousandsSeparator: false).Replace(MinusSign, '-');
    }

    /// <summary>
    /// Formats the raw input buffer for the main display. The buffer keeps trailing decimal points and zeros
    /// that the user typed. Grouping is applied to the integer part only.
    /// </summary>
    public static string FormatEntry(string rawEntry, bool useThousandsSeparator = true)
    {
        if (string.IsNullOrEmpty(rawEntry))
        {
            rawEntry = "0";
        }

        bool negative = rawEntry.StartsWith('-');
        string body = negative ? rawEntry[1..] : rawEntry;
        int dotIndex = body.IndexOf('.');
        string integerPart = dotIndex >= 0 ? body[..dotIndex] : body;
        string? fractionalPart = dotIndex >= 0 ? body[(dotIndex + 1)..] : null;

        if (integerPart.Length == 0)
        {
            integerPart = "0";
        }

        if (useThousandsSeparator)
        {
            integerPart = AddGrouping(integerPart);
        }

        string result = integerPart + (fractionalPart is null ? string.Empty : "." + fractionalPart);
        return (negative ? MinusSign.ToString() : string.Empty) + result;
    }

    /// <summary>Formats an entry buffer as a clipboard-safe number (ASCII sign, no grouping, no trailing decimal point).</summary>
    public static string FormatEntryForClipboard(string rawEntry)
    {
        string text = FormatEntry(rawEntry, useThousandsSeparator: false).Replace(MinusSign, '-');
        if (text.EndsWith('.'))
        {
            text = text[..^1];
        }

        if (text is "-0" or "-0.0" or "")
        {
            return "0";
        }

        return text;
    }

    /// <summary>Converts a decimal to a plain invariant string that can be edited one digit at a time.</summary>
    public static string ToEditableString(decimal value)
    {
        if (value == 0m)
        {
            return "0";
        }

        string text = value.ToString(Invariant);
        if (text.Contains('.'))
        {
            text = text.TrimEnd('0').TrimEnd('.');
        }

        return text == "-0" ? "0" : text;
    }

    private static string FormatScientific(bool negative, decimal abs, int precision)
    {
        int exponent = GetExponent(abs);
        decimal mantissa = exponent >= 0
            ? abs / Pow10(exponent)
            : abs * Pow10(-exponent);

        decimal rounded = decimal.Round(mantissa, precision, MidpointRounding.AwayFromZero);
        if (rounded >= 10m)
        {
            rounded /= 10m;
            exponent++;
        }

        string mantissaText = rounded.ToString("0." + new string('#', precision), Invariant);
        string exponentText = exponent >= 0
            ? "+" + exponent.ToString(Invariant)
            : exponent.ToString(Invariant);

        return (negative ? MinusSign.ToString() : string.Empty) + mantissaText + "E" + exponentText;
    }

    private static int GetExponent(decimal abs)
    {
        string text = abs.ToString(Invariant);
        int dotIndex = text.IndexOf('.');
        if (text[0] != '0')
        {
            int integerLength = dotIndex >= 0 ? dotIndex : text.Length;
            return integerLength - 1;
        }

        for (int i = dotIndex + 1; i < text.Length; i++)
        {
            if (text[i] != '0')
            {
                return -(i - dotIndex);
            }
        }

        return 0;
    }

    private static decimal Pow10(int exponent)
    {
        if (exponent is < 0 or > 28)
        {
            throw new ArgumentOutOfRangeException(nameof(exponent));
        }

        decimal result = 1m;
        for (int i = 0; i < exponent; i++)
        {
            result *= 10m;
        }

        return result;
    }

    private static string AddGrouping(string number)
    {
        int dotIndex = number.IndexOf('.');
        string integerPart = dotIndex >= 0 ? number[..dotIndex] : number;
        string fractionalPart = dotIndex >= 0 ? number[dotIndex..] : string.Empty;
        if (integerPart.Length <= 3)
        {
            return number;
        }

        var builder = new StringBuilder(integerPart.Length + integerPart.Length / 3);
        int leading = integerPart.Length % 3;
        if (leading > 0)
        {
            builder.Append(integerPart, 0, leading);
        }

        for (int i = leading; i < integerPart.Length; i += 3)
        {
            if (builder.Length > 0)
            {
                builder.Append(',');
            }

            builder.Append(integerPart, i, 3);
        }

        builder.Append(fractionalPart);
        return builder.ToString();
    }
}
