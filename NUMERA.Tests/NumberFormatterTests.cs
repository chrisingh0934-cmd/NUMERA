using System.Globalization;
using Numera.Core.Formatting;

namespace Numera.Tests;

public class NumberFormatterTests
{
    [Theory]
    [InlineData("0", "0")]
    [InlineData("0.0", "0")]
    [InlineData("-0.0", "0")]
    [InlineData("5", "5")]
    [InlineData("0.1", "0.1")]
    [InlineData("-5.25", "−5.25")]
    [InlineData("0.3000000000000000000000000000", "0.3")]
    [InlineData("12.500", "12.5")]
    [InlineData("12.00", "12")]
    public void Format_NormalNumbers_TrimsZerosAndUsesTypographicMinus(string value, string expected)
    {
        Assert.Equal(expected, NumberFormatter.Format(decimal.Parse(value, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void Format_PointOnePlusPointTwo_IsPointThree()
    {
        Assert.Equal("0.3", NumberFormatter.Format(0.1m + 0.2m));
    }

    [Theory]
    [InlineData("2.345", 2, "2.35")]
    [InlineData("-2.345", 2, "−2.35")]
    [InlineData("1.005", 2, "1.01")]
    [InlineData("-1.005", 2, "−1.01")]
    [InlineData("2.5", 0, "2.5")] // 0 normalizes to 2 decimal places, 2.5 stays 2.5
    [InlineData("0.12345678901234", 4, "0.1235")]
    [InlineData("0.12345678901234", 6, "0.123457")]
    [InlineData("0.12345678901234", 8, "0.12345679")]
    [InlineData("0.12345678901234", 10, "0.123456789")]
    [InlineData("0.12345678901234", 12, "0.123456789012")]
    public void Format_RoundsHalfAwayFromZeroToDisplayPrecision(string value, int precision, string expected)
    {
        decimal number = decimal.Parse(value, CultureInfo.InvariantCulture);
        Assert.Equal(expected, NumberFormatter.Format(number, precision));
    }

    [Fact]
    public void Format_ThousandsSeparator_CanBeEnabledOrDisabled()
    {
        Assert.Equal("1,234,567.891", NumberFormatter.Format(1234567.891m, 10, useThousandsSeparator: true));
        Assert.Equal("1234567.891", NumberFormatter.Format(1234567.891m, 10, useThousandsSeparator: false));
        Assert.Equal("1,000", NumberFormatter.Format(1000m, 10, useThousandsSeparator: true));
        Assert.Equal("−1,000.5", NumberFormatter.Format(-1000.5m, 10, useThousandsSeparator: true));
        Assert.Equal("999", NumberFormatter.Format(999m, 10, useThousandsSeparator: true));
    }

    [Theory]
    [InlineData("999999999999999", "999,999,999,999,999")]
    [InlineData("1000000000000000", "1E+15")]
    [InlineData("1234567890123456", "1.2345678901E+15")]
    [InlineData("-1234567890123456", "−1.2345678901E+15")]
    [InlineData("9999999999999999", "1E+16")]
    [InlineData("100000000000000000000", "1E+20")]
    [InlineData("1.5", "1.5")]
    public void Format_LargeValues_UseScientificNotationAtQuadrillionThreshold(string value, string expected)
    {
        decimal number = decimal.Parse(value, CultureInfo.InvariantCulture);
        Assert.Equal(expected, NumberFormatter.Format(number, 10));
    }

    [Fact]
    public void Format_DecimalMaxAndMin_RoundWithoutOverflow()
    {
        Assert.Equal("7.9228162514E+28", NumberFormatter.Format(decimal.MaxValue));
        Assert.Equal("−7.9228162514E+28", NumberFormatter.Format(decimal.MinValue));
    }

    [Theory]
    [InlineData("0.0000000001", 10, "0.0000000001")]
    [InlineData("0.00000000001", 10, "1E-11")]
    [InlineData("0.00000000001", 12, "0.00000000001")]
    [InlineData("0.0000000000000000000000000001", 10, "1E-28")]
    [InlineData("-0.0000000000000000000000000001", 10, "−1E-28")]
    [InlineData("1.23456789E-11", 10, "1.23456789E-11")]
    [InlineData("1.23456789E-10", 10, "0.0000000001")]
    [InlineData("0.004", 2, "4E-3")]
    [InlineData("0.004", 4, "0.004")]
    public void Format_SmallValues_UseScientificNotationBelowPrecisionThreshold(string value, int precision, string expected)
    {
        decimal number = decimal.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
        Assert.Equal(expected, NumberFormatter.Format(number, precision));
    }

    [Fact]
    public void Format_IsCultureInvariant()
    {
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        CultureInfo originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Equal("1,234.56", NumberFormatter.Format(1234.56m, 10));
            Assert.Equal("0.5", NumberFormatter.Format(0.5m, 10));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public void FormatForClipboard_UsesAsciiMinusAndNeverGroups()
    {
        Assert.Equal("-1234.5", NumberFormatter.FormatForClipboard(-1234.5m, 10));
        Assert.Equal("1234.5", NumberFormatter.FormatForClipboard(1234.5m, 10));
        Assert.Equal("1E+20", NumberFormatter.FormatForClipboard(1e20m, 10));
        Assert.Equal("-1E+20", NumberFormatter.FormatForClipboard(-1e20m, 10));
        Assert.Equal("0.33", NumberFormatter.FormatForClipboard(1m / 3m, 2));
    }

    [Fact]
    public void FormatEntry_PreservesTypedTextAndGroupsIntegerPart()
    {
        Assert.Equal("1,234,567.890", NumberFormatter.FormatEntry("1234567.890", useThousandsSeparator: true));
        Assert.Equal("1234567.890", NumberFormatter.FormatEntry("1234567.890", useThousandsSeparator: false));
        Assert.Equal("−0.5", NumberFormatter.FormatEntry("-0.5", useThousandsSeparator: true));
        Assert.Equal("0.", NumberFormatter.FormatEntry("0.", useThousandsSeparator: true));
        Assert.Equal("−0", NumberFormatter.FormatEntry("-0", useThousandsSeparator: true));
        Assert.Equal("12,345.", NumberFormatter.FormatEntry("12345.", useThousandsSeparator: true));
    }

    [Fact]
    public void FormatEntryForClipboard_ProducesValidNumericText()
    {
        Assert.Equal("1234.50", NumberFormatter.FormatEntryForClipboard("1234.50"));
        Assert.Equal("12", NumberFormatter.FormatEntryForClipboard("12."));
        Assert.Equal("0", NumberFormatter.FormatEntryForClipboard("-0"));
        Assert.Equal("0", NumberFormatter.FormatEntryForClipboard("-0.0"));
        Assert.Equal("-0.5", NumberFormatter.FormatEntryForClipboard("-0.5"));
    }

    [Fact]
    public void ToEditableString_RemovesTrailingZerosAndKeepsFullPrecision()
    {
        Assert.Equal("0", NumberFormatter.ToEditableString(0m));
        Assert.Equal("12.5", NumberFormatter.ToEditableString(12.50m));
        Assert.Equal("-5", NumberFormatter.ToEditableString(-5.000m));
        Assert.Equal("1000", NumberFormatter.ToEditableString(1000m));
        Assert.Equal("0.000000000000000000000000001", NumberFormatter.ToEditableString(0.000000000000000000000000001m));
        Assert.Equal("0.3333333333333333333333333333", NumberFormatter.ToEditableString(1m / 3m));
    }

    [Fact]
    public void PrecisionNormalization_MapsUnsupportedValues()
    {
        Assert.Equal(2, Numera.Core.Models.DisplayPrecision.Normalize(-100));
        Assert.Equal(2, Numera.Core.Models.DisplayPrecision.Normalize(0));
        Assert.Equal(6, Numera.Core.Models.DisplayPrecision.Normalize(7));
        Assert.Equal(8, Numera.Core.Models.DisplayPrecision.Normalize(9));
        Assert.Equal(12, Numera.Core.Models.DisplayPrecision.Normalize(99));
        Assert.Equal("1.23", NumberFormatter.Format(1.234m, 3)); // 3 normalizes to 2 (nearest supported)
    }
}
