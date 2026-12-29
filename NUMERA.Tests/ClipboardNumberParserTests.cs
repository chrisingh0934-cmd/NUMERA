using Numera.Core.Calculations;

namespace Numera.Tests;

public class ClipboardNumberParserTests
{
    [Theory]
    [InlineData("42", 42)]
    [InlineData("-42", -42)]
    [InlineData("+42", 42)]
    [InlineData("  42  ", 42)]
    [InlineData("0", 0)]
    [InlineData("-0", 0)]
    [InlineData("3.14159", 3.14159)]
    [InlineData(".5", 0.5)]
    [InlineData("5.", 5)]
    [InlineData("+.5", 0.5)]
    [InlineData("1,234", 1234)]
    [InlineData("1,234.56", 1234.56)]
    [InlineData("12,345,678.9", 12345678.9)]
    [InlineData("1,234,567.", 1234567)]
    [InlineData("−5.5", -5.5)]
    [InlineData("1.5E+20", 1.5e20)]
    [InlineData("1e-10", 1e-10)]
    [InlineData("-2.5E+3", -2500)]
    [InlineData("1E-28", 1e-28)]
    [InlineData("0.0000000000000000000000000001", 1e-28)]
    [InlineData("0E-100", 0)]
    public void TryParse_ValidNumbers_ReturnsTrue(string text, double expected)
    {
        Assert.True(ClipboardNumberParser.TryParse(text, out decimal value));
        Assert.Equal((decimal)expected, value);
    }

    [Fact]
    public void TryParse_DecimalMaxValue_IsAccepted()
    {
        Assert.True(ClipboardNumberParser.TryParse("79228162514264337593543950335", out decimal value));
        Assert.Equal(decimal.MaxValue, value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("12abc")]
    [InlineData("1,23")]
    [InlineData("12,34,567")]
    [InlineData("1,234,56.7")]
    [InlineData("1.2.3")]
    [InlineData("1..2")]
    [InlineData("--1")]
    [InlineData("+-1")]
    [InlineData("1-")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("-Infinity")]
    [InlineData("∞")]
    [InlineData("1e")]
    [InlineData("e5")]
    [InlineData("1e+")]
    [InlineData("1,234e5")]
    [InlineData("1e5.2")]
    [InlineData("1 234")]
    [InlineData("1\t234")]
    [InlineData("0x10")]
    [InlineData("$5")]
    [InlineData("5%")]
    [InlineData("(5)")]
    [InlineData("79228162514264337593543950336")]
    [InlineData("-79228162514264337593543950336")]
    [InlineData("1E+29")]
    [InlineData("1E-100")]
    [InlineData("1e999")]
    [InlineData("1,000,000,000,000,000,000,000,000,000,000")]
    public void TryParse_InvalidOrOutOfRangeText_ReturnsFalse(string? text)
    {
        Assert.False(ClipboardNumberParser.TryParse(text, out decimal value));
        Assert.Equal(0m, value);
    }

    [Fact]
    public void TryParse_LengthLimit_RejectsOverlongText()
    {
        Assert.False(ClipboardNumberParser.TryParse("1" + new string('0', 100), out _));
        Assert.False(ClipboardNumberParser.TryParse(new string('9', 200), out _));
    }

    [Fact]
    public void TryParse_ScientificResult_CopiedByFormatter_CanBePastedBack()
    {
        decimal original = 1.5e20m;
        string clipboard = Numera.Core.Formatting.NumberFormatter.FormatForClipboard(original, 10);
        Assert.Equal("1.5E+20", clipboard);
        Assert.True(ClipboardNumberParser.TryParse(clipboard, out decimal parsed));
        Assert.Equal(original, parsed);

        string grouped = Numera.Core.Formatting.NumberFormatter.Format(-1234567.89m, 10, useThousandsSeparator: true);
        Assert.Equal("−1,234,567.89", grouped);
        Assert.True(ClipboardNumberParser.TryParse(grouped, out decimal parsedGrouped));
        Assert.Equal(-1234567.89m, parsedGrouped);
    }
}
