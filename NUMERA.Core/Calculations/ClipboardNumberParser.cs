using System.Globalization;
using System.Text.RegularExpressions;

namespace Numera.Core.Calculations;

/// <summary>
/// Validates clipboard text before it reaches the calculator. Accepted forms are plain decimal numbers
/// (optionally with correctly grouped commas), a leading sign, or scientific notation such as 1.5E+20.
/// </summary>
public static partial class ClipboardNumberParser
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    [GeneratedRegex(@"^[+-]?(?:(?:\d{1,3}(?:,\d{3})+|\d+)(?:\.\d*)?|\.\d+)$", RegexOptions.CultureInvariant)]
    private static partial Regex PlainNumberRegex();

    [GeneratedRegex(@"^[+-]?(?:(?:\d+(?:\.\d*)?)|(?:\.\d+))[eE][+-]?\d{1,3}$", RegexOptions.CultureInvariant)]
    private static partial Regex ScientificNumberRegex();

    public static bool TryParse(string? text, out decimal value)
    {
        value = 0m;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string candidate = text.Replace('\u00A0', ' ').Trim().Replace('\u2212', '-');
        if (candidate.Length == 0 || candidate.Length > 80)
        {
            return false;
        }

        if (PlainNumberRegex().IsMatch(candidate))
        {
            string cleaned = candidate.Replace(",", string.Empty);
            if (!decimal.TryParse(cleaned, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, Invariant, out decimal parsed))
            {
                return false;
            }

            value = parsed == 0m ? 0m : parsed;
            return true;
        }

        if (ScientificNumberRegex().IsMatch(candidate))
        {
            if (!decimal.TryParse(candidate, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, Invariant, out decimal parsed))
            {
                return false;
            }

            // Reject non-zero values that silently underflowed to zero.
            if (parsed == 0m && MantissaIsNonZero(candidate))
            {
                return false;
            }

            value = parsed == 0m ? 0m : parsed;
            return true;
        }

        return false;
    }

    private static bool MantissaIsNonZero(string scientificText)
    {
        int exponentIndex = scientificText.IndexOfAny(['e', 'E']);
        string mantissa = exponentIndex >= 0 ? scientificText[..exponentIndex] : scientificText;
        foreach (char c in mantissa)
        {
            if (c is >= '1' and <= '9')
            {
                return true;
            }
        }

        return false;
    }
}
