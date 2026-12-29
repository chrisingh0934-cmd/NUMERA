using System.Globalization;
using Numera.Core.Calculations;
using Numera.Core.Formatting;

namespace Numera.Tests;

/// <summary>Deterministic randomized sequences, recovery matrices and long-chain regression tests.</summary>
public class RobustnessTests
{
    private static readonly int[] Precisions = [2, 4, 6, 8, 10, 12];

    private static readonly decimal[] PastedValues =
    [
        0m,
        1m,
        -1m,
        0.5m,
        123456789.123456789m,
        0.00000000000000000001m,
        0.0000000001m,
        decimal.MaxValue,
        decimal.MinValue
    ];

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(42)]
    [InlineData(1337)]
    [InlineData(90210)]
    [InlineData(555555)]
    public void RandomKeySequences_NeverThrowAndAlwaysKeepConsistentSnapshots(int seed)
    {
        var rng = new Random(seed);
        var engine = new CalculatorEngine();
        var options = new CalculatorDisplayOptions
        {
            Precision = Precisions[rng.Next(Precisions.Length)],
            UseThousandsSeparator = rng.Next(2) == 0
        };
        engine.DisplayOptions = options;

        int completions = 0;
        engine.CalculationCompleted += (_, _) => completions++;

        for (int step = 0; step < 500; step++)
        {
            int action = rng.Next(100);
            string operation;

            if (action < 34)
            {
                operation = "digit";
                engine.InputDigit(rng.Next(10));
            }
            else if (action < 38)
            {
                operation = "invalid digit";
                engine.InputDigit(rng.Next(-3, 14));
            }
            else if (action < 46)
            {
                operation = "decimal";
                engine.InputDecimalPoint();
            }
            else if (action < 59)
            {
                operation = "operator";
                engine.ApplyOperator((BinaryOperator)rng.Next(4));
            }
            else if (action < 67)
            {
                operation = "unary";
                engine.ApplyUnary((UnaryOperation)rng.Next(3));
            }
            else if (action < 73)
            {
                operation = "percent";
                engine.ApplyPercent();
            }
            else if (action < 82)
            {
                operation = "equals";
                engine.Equals();
            }
            else if (action < 86)
            {
                operation = "toggle sign";
                engine.ToggleSign();
            }
            else if (action < 89)
            {
                operation = "backspace";
                engine.Backspace();
            }
            else if (action < 91)
            {
                operation = "clear entry";
                engine.ClearEntry();
            }
            else if (action < 92)
            {
                operation = "clear all";
                engine.ClearAll();
            }
            else if (action < 96)
            {
                operation = "memory";
                switch (rng.Next(5))
                {
                    case 0: engine.MemoryClear(); break;
                    case 1: engine.MemoryRecall(); break;
                    case 2: engine.MemoryAdd(); break;
                    case 3: engine.MemorySubtract(); break;
                    default: engine.MemoryStore(); break;
                }
            }
            else
            {
                operation = "paste";
                engine.InputPastedValue(PastedValues[rng.Next(PastedValues.Length)]);
            }

            CalculatorSnapshot snapshot = engine.Snapshot;
            AssertSnapshotInvariants(snapshot, options, $"seed {seed}, step {step}, action {operation}");

            if (!snapshot.IsError && snapshot.DisplayValue == 0m && !snapshot.IsEntering)
            {
                Assert.Equal("0", snapshot.DisplayText);
                Assert.Equal("0", snapshot.ClipboardText);
            }
        }

        // Every random walk must be able to leave any error state and return to a clean, usable calculator.
        if (engine.Snapshot.IsError)
        {
            engine.InputDigit(9);
        }

        Assert.False(engine.Snapshot.IsError);
        engine.ClearAll();
        Assert.Equal("0", engine.Snapshot.DisplayText);
        Assert.Equal(0m, engine.Snapshot.DisplayValue);
        Assert.Empty(engine.Snapshot.SecondaryText);

        engine.InputDigit(2);
        engine.ApplyOperator(BinaryOperator.Add);
        engine.InputDigit(2);
        engine.Equals();
        Assert.Equal("4", engine.Snapshot.DisplayText);
        Assert.True(completions > 0);
    }

    [Theory]
    [InlineData("divide")]
    [InlineData("sqrt")]
    [InlineData("overflow")]
    [InlineData("underflow")]
    [InlineData("reciprocal")]
    public void Errors_RecoverThroughEveryPath_AndPreserveMemory(string fault)
    {
        (CalculatorError Error, string Display, Action<CalculatorEngine> Trigger) faultCase = fault switch
        {
            "divide" => (
                CalculatorError.DivisionByZero,
                "Cannot divide by zero",
                e => e.Enter("8").Press(BinaryOperator.Divide).Enter("0").Equals()),
            "sqrt" => (
                CalculatorError.NegativeSquareRoot,
                "Invalid input",
                e => { e.InputPastedValue(-9m); e.ApplyUnary(UnaryOperation.SquareRoot); }),
            "overflow" => (
                CalculatorError.Overflow,
                "Overflow",
                e => e.Enter("10000000000000000").Unary(UnaryOperation.Square)),
            "underflow" => (
                CalculatorError.Underflow,
                "Result too small",
                e => e.Enter("0.00000000000000000001").Press(BinaryOperator.Divide).Enter("100000000000000000000").Equals()),
            "reciprocal" => (
                CalculatorError.DivisionByZero,
                "Cannot divide by zero",
                e => { e.InputPastedValue(0m); e.ApplyUnary(UnaryOperation.Reciprocal); }),
            _ => throw new ArgumentOutOfRangeException(nameof(fault))
        };
        (CalculatorError expectedError, string expectedDisplay, Action<CalculatorEngine> trigger) = faultCase;

        foreach (string path in new[] { "digit", "clear", "clearEntry", "backspace" })
        {
            var engine = new CalculatorEngine();
            engine.InputPastedValue(42m);
            engine.MemoryStore();
            engine.ClearAll();

            trigger(engine);

            CalculatorSnapshot errorState = engine.Snapshot;
            Assert.True(errorState.IsError, path);
            Assert.Equal(expectedError, errorState.Error);
            Assert.Equal(expectedDisplay, errorState.DisplayText);
            Assert.Contains("Escape", errorState.ErrorDetail, StringComparison.Ordinal);
            Assert.Equal(string.Empty, errorState.ClipboardText);
            Assert.True(errorState.HasMemory);
            Assert.Equal(42m, errorState.MemoryValue);

            switch (path)
            {
                case "digit":
                    engine.InputDigit(7);
                    Assert.Equal("7", engine.Snapshot.DisplayText);
                    break;
                case "clear":
                    engine.ClearAll();
                    Assert.Equal("0", engine.Snapshot.DisplayText);
                    break;
                case "clearEntry":
                    engine.ClearEntry();
                    Assert.Equal("0", engine.Snapshot.DisplayText);
                    break;
                case "backspace":
                    engine.Backspace();
                    Assert.Equal("0", engine.Snapshot.DisplayText);
                    break;
            }

            Assert.False(engine.Snapshot.IsError);
            Assert.Equal(CalculatorError.None, engine.Snapshot.Error);
            Assert.True(engine.Snapshot.HasMemory, path);
            Assert.Equal(42m, engine.Snapshot.MemoryValue);

            // The calculator must be immediately usable after recovery.
            if (path != "digit")
            {
                engine.ClearAll();
            }

            engine.ClearAll();
            engine.InputDigit(2);
            engine.ApplyOperator(BinaryOperator.Add);
            engine.InputDigit(2);
            engine.Equals();
            Assert.Equal("4", engine.Snapshot.DisplayText);
        }
    }

    [Fact]
    public void LongMixedChain_UsesExactDecimalArithmetic()
    {
        var engine = new CalculatorEngine();

        engine.InputDigit(0);
        for (int i = 0; i < 100; i++)
        {
            engine.ApplyOperator(BinaryOperator.Add);
            engine.InputDigit(0);
            engine.InputDecimalPoint();
            engine.InputDigit(1);
            engine.Equals();
        }

        Assert.Equal("10", engine.Snapshot.DisplayText);

        for (int i = 0; i < 50; i++)
        {
            engine.ApplyOperator(BinaryOperator.Subtract);
            engine.InputDigit(0);
            engine.InputDecimalPoint();
            engine.InputDigit(1);
            engine.Equals();
        }

        Assert.Equal("5", engine.Snapshot.DisplayText);

        engine.ApplyOperator(BinaryOperator.Multiply);
        engine.InputDigit(3);
        engine.Equals();
        Assert.Equal("15", engine.Snapshot.DisplayText);

        engine.ApplyOperator(BinaryOperator.Divide);
        engine.InputDigit(0);
        engine.InputDecimalPoint();
        engine.InputDigit(3);
        engine.Equals();
        Assert.Equal("50", engine.Snapshot.DisplayText);
        Assert.Equal(50m, engine.Snapshot.DisplayValue);
    }

    [Fact]
    public void RepeatedEquals_RepeatsDivisionAndSubtractionOperand()
    {
        var (engine, history) = (new CalculatorEngine(), new List<CalculationCompletedEventArgs>());
        engine.CalculationCompleted += (_, e) => history.Add(e);

        engine.Enter("100").Press(BinaryOperator.Divide).Enter("10").Equals();
        Assert.Equal("10", engine.Snapshot.DisplayText);
        engine.Equals();
        Assert.Equal("1", engine.Snapshot.DisplayText);
        engine.Equals();
        Assert.Equal("0.1", engine.Snapshot.DisplayText);
        engine.Equals();
        Assert.Equal("0.01", engine.Snapshot.DisplayText);

        engine.ClearAll();
        engine.Enter("2").Press(BinaryOperator.Subtract).Enter("5").Equals();
        Assert.Equal("−3", engine.Snapshot.DisplayText);
        engine.Equals();
        Assert.Equal("−8", engine.Snapshot.DisplayText);
        engine.Equals();
        Assert.Equal("−13", engine.Snapshot.DisplayText);

        Assert.Equal(7, history.Count);
        Assert.Equal(-13m, history[^1].Result);
    }

    [Theory]
    [InlineData("0", 10)]
    [InlineData("0.1", 10)]
    [InlineData("1", 10)]
    [InlineData("0.30000000000000004", 12)]
    [InlineData("123456789.123456789", 12)]
    [InlineData("-0.0000000000123", 10)]
    [InlineData("999999999999999.9999", 12)]
    [InlineData("0.0000000000000000000000000001", 10)]
    [InlineData("79228162514264337593543950335", 10)]
    [InlineData("-79228162514264337593543950335", 4)]
    [InlineData("150000000000000000000", 10)]
    [InlineData("1234567890123456789", 2)]
    public void ClipboardFormatting_IsAcceptedByParserAndStable(string rawValue, int precision)
    {
        decimal value = decimal.Parse(rawValue, NumberStyles.Float, CultureInfo.InvariantCulture);
        string clipboard = NumberFormatter.FormatForClipboard(value, precision);

        Assert.DoesNotContain(",", clipboard);
        Assert.DoesNotContain("−", clipboard);
        Assert.True(ClipboardNumberParser.TryParse(clipboard, out decimal parsed), clipboard);
        Assert.Equal(clipboard, NumberFormatter.FormatForClipboard(parsed, precision));
    }

    private static void AssertSnapshotInvariants(CalculatorSnapshot snapshot, CalculatorDisplayOptions options, string context)
    {
        Assert.False(string.IsNullOrWhiteSpace(snapshot.DisplayText), context + ": display text was empty");
        Assert.DoesNotContain('\n', snapshot.DisplayText);
        Assert.DoesNotContain('\r', snapshot.DisplayText);
        Assert.DoesNotContain('\n', snapshot.SecondaryText);
        Assert.DoesNotContain('\r', snapshot.SecondaryText);

        if (snapshot.IsError)
        {
            Assert.NotEqual(CalculatorError.None, snapshot.Error);
            Assert.Equal(string.Empty, snapshot.ClipboardText);
            Assert.False(string.IsNullOrWhiteSpace(snapshot.ErrorMessage), context + ": error message missing");
            Assert.False(string.IsNullOrWhiteSpace(snapshot.ErrorDetail), context + ": error detail missing");
            Assert.Equal(snapshot.ErrorMessage, snapshot.DisplayText);
            return;
        }

        Assert.Equal(CalculatorError.None, snapshot.Error);
        Assert.False(string.IsNullOrWhiteSpace(snapshot.ClipboardText), context + ": clipboard text missing");
        Assert.True(
            ClipboardNumberParser.TryParse(snapshot.ClipboardText, out decimal parsed),
            $"{context}: clipboard text '{snapshot.ClipboardText}' could not be parsed");

        if (snapshot.IsEntering)
        {
            Assert.Equal(snapshot.DisplayValue, parsed);
        }
        else
        {
            Assert.Equal(
                snapshot.ClipboardText,
                NumberFormatter.FormatForClipboard(parsed, options.Precision));
        }

        if (snapshot.HasMemory)
        {
            Assert.False(string.IsNullOrWhiteSpace(snapshot.MemoryText), context + ": memory text missing");
        }
    }
}
