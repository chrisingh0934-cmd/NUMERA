using Numera.Core.Calculations;

namespace Numera.Tests;

public class CalculatorEngineTests
{
    private static (CalculatorEngine Engine, List<CalculationCompletedEventArgs> History) Create()
    {
        var engine = new CalculatorEngine();
        var history = new List<CalculationCompletedEventArgs>();
        engine.CalculationCompleted += (_, args) => history.Add(args);
        return (engine, history);
    }

    [Fact]
    public void Addition_TwoPlusTwo_IsFour()
    {
        var (engine, history) = Create();
        engine.Enter("2").Press(BinaryOperator.Add).Enter("2").Equals();

        Assert.Equal("4", engine.Snapshot.DisplayText);
        Assert.Equal("2 + 2 =", engine.Snapshot.SecondaryText);
        Assert.Equal(4m, engine.Snapshot.DisplayValue);
        var completed = Assert.Single(history);
        Assert.Equal("2 + 2 =", completed.Expression);
        Assert.Equal(4m, completed.Result);
    }

    [Fact]
    public void Subtraction_TenMinusFifteen_IsNegativeFive()
    {
        var (engine, _) = Create();
        engine.Enter("10").Press(BinaryOperator.Subtract).Enter("15").Equals();

        Assert.Equal("−5", engine.Snapshot.DisplayText);
        Assert.Equal(-5m, engine.Snapshot.DisplayValue);
        Assert.Equal("-5", engine.Snapshot.ClipboardText);
        Assert.Equal("10 − 15 =", engine.Snapshot.SecondaryText);
    }

    [Fact]
    public void Multiplication_TwelveTimesTwelve_IsOneHundredFortyFour()
    {
        var (engine, _) = Create();
        engine.Enter("12").Press(BinaryOperator.Multiply).Enter("12").Equals();
        Assert.Equal("144", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void Division_HundredDividedByFour_IsTwentyFive()
    {
        var (engine, _) = Create();
        engine.Enter("100").Press(BinaryOperator.Divide).Enter("4").Equals();
        Assert.Equal("25", engine.Snapshot.DisplayText);
        Assert.Equal("100 ÷ 4 =", engine.Snapshot.SecondaryText);
    }

    [Fact]
    public void DecimalAddition_PointOnePlusPointTwo_IsPointThree()
    {
        var (engine, _) = Create();
        engine.Enter("0.1").Press(BinaryOperator.Add).Enter("0.2").Equals();
        Assert.Equal("0.3", engine.Snapshot.DisplayText);
        Assert.Equal(0.3m, engine.Snapshot.DisplayValue);
    }

    [Theory]
    [InlineData("200", BinaryOperator.Add, "10", "220", "200 + 10% =")]
    [InlineData("200", BinaryOperator.Subtract, "10", "180", "200 − 10% =")]
    [InlineData("200", BinaryOperator.Multiply, "10", "20", "200 × 10% =")]
    [InlineData("200", BinaryOperator.Divide, "10", "2,000", "200 ÷ 10% =")]
    public void Percent_WithPendingOperation_UsesImmediateExecutionSemantics(
        string left,
        BinaryOperator operation,
        string right,
        string expectedResult,
        string expectedExpression)
    {
        var (engine, history) = Create();
        engine.Enter(left).Press(operation).Enter(right).Percent();

        Assert.Equal(expectedExpression.TrimEnd('=', ' '), engine.Snapshot.SecondaryText);

        engine.Equals();
        Assert.Equal(expectedResult, engine.Snapshot.DisplayText);
        Assert.Equal(expectedExpression, engine.Snapshot.SecondaryText);
        Assert.Equal(expectedExpression, Assert.Single(history).Expression);
    }

    [Fact]
    public void SquareRoot_OfEightyOne_IsNine()
    {
        var (engine, history) = Create();
        engine.Enter("81").Unary(UnaryOperation.SquareRoot);

        Assert.Equal("9", engine.Snapshot.DisplayText);
        Assert.Equal("√(81) =", engine.Snapshot.SecondaryText);
        var completed = Assert.Single(history);
        Assert.Equal("√(81) =", completed.Expression);
        Assert.Equal(9m, completed.Result);
    }

    [Fact]
    public void Square_OfTwelve_IsOneHundredFortyFour()
    {
        var (engine, history) = Create();
        engine.Enter("12").Unary(UnaryOperation.Square);

        Assert.Equal("144", engine.Snapshot.DisplayText);
        Assert.Equal("(12)² =", engine.Snapshot.SecondaryText);
        Assert.Equal("(12)² =", Assert.Single(history).Expression);
    }

    [Fact]
    public void Reciprocal_OfFour_IsPointTwentyFive()
    {
        var (engine, history) = Create();
        engine.Enter("4").Unary(UnaryOperation.Reciprocal);

        Assert.Equal("0.25", engine.Snapshot.DisplayText);
        Assert.Equal("1/(4) =", engine.Snapshot.SecondaryText);
        Assert.Equal("1/(4) =", Assert.Single(history).Expression);
    }

    [Fact]
    public void RepeatedEquals_FivePlusTwo_RepeatsSevenNineEleven()
    {
        var (engine, history) = Create();
        engine.Enter("5").Press(BinaryOperator.Add).Enter("2").Equals();
        Assert.Equal("7", engine.Snapshot.DisplayText);
        Assert.Equal("5 + 2 =", engine.Snapshot.SecondaryText);

        engine.Equals();
        Assert.Equal("9", engine.Snapshot.DisplayText);
        Assert.Equal("7 + 2 =", engine.Snapshot.SecondaryText);

        engine.Equals();
        Assert.Equal("11", engine.Snapshot.DisplayText);
        Assert.Equal("9 + 2 =", engine.Snapshot.SecondaryText);

        Assert.Equal(["5 + 2 =", "7 + 2 =", "9 + 2 ="], history.Select(item => item.Expression).ToArray());
        Assert.Equal([7m, 9m, 11m], history.Select(item => item.Result).ToArray());
    }

    [Fact]
    public void Equals_WithoutOperation_DoesNotAddHistory()
    {
        var (engine, history) = Create();
        engine.Enter("5").Equals();

        Assert.Equal("5", engine.Snapshot.DisplayText);
        Assert.Empty(engine.Snapshot.SecondaryText);
        Assert.Empty(history);
        Assert.False(engine.Snapshot.IsEntering);
    }

    [Theory]
    [InlineData("2", BinaryOperator.Add, "3", BinaryOperator.Multiply, "4", "20", "2 + 3 × 4 =")]
    [InlineData("2", BinaryOperator.Multiply, "3", BinaryOperator.Add, "4", "10", "2 × 3 + 4 =")]
    [InlineData("10", BinaryOperator.Subtract, "2", BinaryOperator.Subtract, "3", "5", "10 − 2 − 3 =")]
    [InlineData("100", BinaryOperator.Divide, "5", BinaryOperator.Divide, "2", "10", "100 ÷ 5 ÷ 2 =")]
    [InlineData("2", BinaryOperator.Add, "3", BinaryOperator.Add, "4", "9", "2 + 3 + 4 =")]
    public void ChainedOperations_UseImmediateExecution(
        string first,
        BinaryOperator firstOperator,
        string second,
        BinaryOperator secondOperator,
        string third,
        string expected,
        string expectedExpression)
    {
        var (engine, history) = Create();
        engine.Enter(first).Press(firstOperator).Enter(second);

        // Pressing the next operator completes the pending operation immediately.
        engine.Press(secondOperator);
        engine.Enter(third).Equals();

        Assert.Equal(expected, engine.Snapshot.DisplayText);
        Assert.Equal(expectedExpression, engine.Snapshot.SecondaryText);
        Assert.Equal(expectedExpression, Assert.Single(history).Expression);
    }

    [Fact]
    public void ChainedOperation_ShowsIntermediateResultAndFullExpression()
    {
        var (engine, history) = Create();
        engine.Enter("2").Press(BinaryOperator.Add).Enter("3");
        Assert.Equal("2 + 3", engine.Snapshot.SecondaryText);

        engine.Press(BinaryOperator.Multiply);
        Assert.Equal("5", engine.Snapshot.DisplayText);
        Assert.Equal("2 + 3 ×", engine.Snapshot.SecondaryText);
        Assert.Empty(history);

        engine.Enter("4");
        Assert.Equal("2 + 3 × 4", engine.Snapshot.SecondaryText);
        engine.Equals();
        Assert.Equal("20", engine.Snapshot.DisplayText);
        Assert.Equal(20m, Assert.Single(history).Result);
    }

    [Theory]
    [InlineData(BinaryOperator.Add, BinaryOperator.Multiply, "5 + × 3 =", "15", "5 × 3 =")]
    [InlineData(BinaryOperator.Add, BinaryOperator.Add, "5 + + 3 =", "8", "5 + 3 =")]
    [InlineData(BinaryOperator.Multiply, BinaryOperator.Divide, "5 × ÷ 3 =", "1.6666666667", "5 ÷ 3 =")]
    [InlineData(BinaryOperator.Subtract, BinaryOperator.Multiply, "5 − × 3 =", "15", "5 × 3 =")]
    public void RepeatedOperator_ReplacesPendingOperatorWithoutEvaluating(
        BinaryOperator firstOperator,
        BinaryOperator replacement,
        string sequence,
        string expected,
        string expectedExpression)
    {
        var (engine, history) = Create();
        engine.Enter("5").Press(firstOperator).Press(replacement).Enter("3").Equals();

        Assert.Equal(expected, engine.Snapshot.DisplayText);
        Assert.Equal(expectedExpression, engine.Snapshot.SecondaryText);
        Assert.Equal(expectedExpression, Assert.Single(history).Expression);
    }

    [Fact]
    public void RepeatedOperator_AfterChain_ReplacesTrailingOperator()
    {
        var (engine, _) = Create();
        engine.Enter("2").Press(BinaryOperator.Add).Enter("3").Press(BinaryOperator.Multiply);
        Assert.Equal("5", engine.Snapshot.DisplayText);
        Assert.Equal("2 + 3 ×", engine.Snapshot.SecondaryText);

        engine.Press(BinaryOperator.Add);
        Assert.Equal("2 + 3 +", engine.Snapshot.SecondaryText);
        Assert.Equal("5", engine.Snapshot.DisplayText);

        engine.Enter("4").Equals();
        Assert.Equal("9", engine.Snapshot.DisplayText);
        Assert.Equal("2 + 3 + 4 =", engine.Snapshot.SecondaryText);
    }

    [Theory]
    [InlineData(BinaryOperator.Add, "5 + 5 =", "10", "15")]
    [InlineData(BinaryOperator.Subtract, "5 − 5 =", "0", "−5")]
    [InlineData(BinaryOperator.Multiply, "5 × 5 =", "25", "125")]
    [InlineData(BinaryOperator.Divide, "5 ÷ 5 =", "1", "0.2")]
    public void Equals_WithoutSecondOperand_UsesAccumulator(BinaryOperator operation, string expression, string first, string second)
    {
        var (engine, _) = Create();
        engine.Enter("5").Press(operation).Equals();

        Assert.Equal(first, engine.Snapshot.DisplayText);
        Assert.Equal(expression, engine.Snapshot.SecondaryText);

        engine.Equals();
        Assert.Equal(second, engine.Snapshot.DisplayText);
    }

    [Fact]
    public void UnaryOperations_CanApplyToTheSecondOperand()
    {
        var (engine, history) = Create();
        engine.Enter("5").Press(BinaryOperator.Add).Enter("9").Unary(UnaryOperation.SquareRoot);
        Assert.Equal("3", engine.Snapshot.DisplayText);
        Assert.Equal("5 + √(9)", engine.Snapshot.SecondaryText);
        Assert.Empty(history);

        engine.Equals();
        Assert.Equal("8", engine.Snapshot.DisplayText);
        Assert.Equal("5 + √(9) =", engine.Snapshot.SecondaryText);
        Assert.Equal("5 + √(9) =", Assert.Single(history).Expression);
    }

    [Fact]
    public void UnaryOperations_OnSecondOperand_ComposeExpressions()
    {
        var (engine, _) = Create();
        engine.Enter("2").Press(BinaryOperator.Add).Enter("3").Unary(UnaryOperation.Square).Equals();
        Assert.Equal("11", engine.Snapshot.DisplayText);
        Assert.Equal("2 + (3)² =", engine.Snapshot.SecondaryText);

        engine.ClearAll();
        engine.Enter("5").Press(BinaryOperator.Add).Enter("4").Unary(UnaryOperation.Reciprocal).Equals();
        Assert.Equal("5.25", engine.Snapshot.DisplayText);
        Assert.Equal("5 + 1/(4) =", engine.Snapshot.SecondaryText);
    }

    [Fact]
    public void UnaryOperation_AfterOperatorWithoutOperand_IsIgnored()
    {
        var (engine, history) = Create();
        engine.Enter("9").Press(BinaryOperator.Add).Unary(UnaryOperation.SquareRoot);

        Assert.Equal("9", engine.Snapshot.DisplayText);
        Assert.Equal("9 +", engine.Snapshot.SecondaryText);
        Assert.Empty(history);

        engine.Enter("16").Equals();
        Assert.Equal("25", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void Percent_WithoutPendingOperation_DividesByHundredAndRecordsHistory()
    {
        var (engine, history) = Create();
        engine.Enter("200").Percent();

        Assert.Equal("2", engine.Snapshot.DisplayText);
        Assert.Equal("200% =", engine.Snapshot.SecondaryText);
        Assert.Equal("200% =", Assert.Single(history).Expression);
        Assert.Equal(2m, history[0].Result);

        engine.Equals();
        Assert.Single(history);
    }

    [Fact]
    public void Percent_IgnoredWhenWaitingForSecondOperand()
    {
        var (engine, history) = Create();
        engine.Enter("200").Press(BinaryOperator.Add).Percent();
        Assert.Equal("200", engine.Snapshot.DisplayText);
        Assert.Equal("200 +", engine.Snapshot.SecondaryText);

        engine.Enter("10").Equals();
        Assert.Equal("210", engine.Snapshot.DisplayText);
        Assert.Equal("200 + 10 =", Assert.Single(history).Expression);
    }

    [Fact]
    public void Percent_WithNegativeOperand_ReducesForAddition()
    {
        var (engine, _) = Create();
        engine.Enter("200").Press(BinaryOperator.Add).Enter("-10").Percent().Equals();
        Assert.Equal("180", engine.Snapshot.DisplayText);
        Assert.Equal("200 + −10% =", engine.Snapshot.SecondaryText);
    }

    [Fact]
    public void Percent_CanBeChained()
    {
        var (engine, history) = Create();
        engine.Enter("200").Press(BinaryOperator.Add).Enter("10").Percent();
        Assert.Equal("20", engine.Snapshot.DisplayText);
        Assert.Equal("200 + 10%", engine.Snapshot.SecondaryText);

        engine.Press(BinaryOperator.Add);
        Assert.Equal("220", engine.Snapshot.DisplayText);
        Assert.Equal("200 + 10% +", engine.Snapshot.SecondaryText);

        engine.Enter("5").Equals();
        Assert.Equal("225", engine.Snapshot.DisplayText);
        Assert.Equal("200 + 10% + 5 =", engine.Snapshot.SecondaryText);
        Assert.Equal("200 + 10% + 5 =", Assert.Single(history).Expression);
    }

    [Fact]
    public void Percent_WithVeryLargeBase_AvoidsIntermediateOverflow()
    {
        var (engine, _) = Create();
        engine.Enter("700000000000000").Press(BinaryOperator.Multiply).Enter("100000000000000").Equals();
        Assert.Equal(70_000_000_000_000_000_000_000_000_000m, engine.Snapshot.DisplayValue);

        engine.Press(BinaryOperator.Add).Enter("10").Percent().Equals();
        Assert.Equal(77_000_000_000_000_000_000_000_000_000m, engine.Snapshot.DisplayValue);
        Assert.Equal("7.7E+28", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void DisplayPrecision_RoundsOnlyTheDisplay_NotSubsequentCalculations()
    {
        var (engine, _) = Create();
        engine.DisplayOptions = new CalculatorDisplayOptions { Precision = 2, UseThousandsSeparator = true };
        engine.Enter("1").Press(BinaryOperator.Divide).Enter("3").Equals();
        Assert.Equal("0.33", engine.Snapshot.DisplayText);

        engine.Press(BinaryOperator.Multiply).Enter("3").Equals();
        Assert.Equal("1", engine.Snapshot.DisplayText);
        Assert.Equal(0.9999999999999999999999999999m, engine.Snapshot.DisplayValue);
    }

    [Fact]
    public void DisplayPrecision_TwelveDigits_ShowsMoreDecimalsImmediately()
    {
        var (engine, _) = Create();
        engine.Enter("1").Press(BinaryOperator.Divide).Enter("3").Equals();
        Assert.Equal("0.3333333333", engine.Snapshot.DisplayText);

        engine.DisplayOptions = new CalculatorDisplayOptions { Precision = 12, UseThousandsSeparator = true };
        Assert.Equal("0.333333333333", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void ThousandsSeparator_AffectsDisplayAndExpression_NotClipboard()
    {
        var (engine, _) = Create();
        engine.Enter("1234567").Press(BinaryOperator.Add).Enter("0.89");
        Assert.Equal("0.89", engine.Snapshot.DisplayText);
        Assert.Equal("1,234,567 + 0.89", engine.Snapshot.SecondaryText);
        Assert.Equal("0.89", engine.Snapshot.ClipboardText);

        engine.Equals();
        Assert.Equal("1,234,567.89", engine.Snapshot.DisplayText);
        Assert.Equal("1234567.89", engine.Snapshot.ClipboardText);

        engine.DisplayOptions = new CalculatorDisplayOptions { Precision = 10, UseThousandsSeparator = false };
        Assert.Equal("1234567.89", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void ScientificNotation_IsUsedForVeryLargeAndVerySmallResults()
    {
        var (engine, _) = Create();
        engine.Enter("1000000000").Press(BinaryOperator.Multiply).Enter("1000000").Equals();
        Assert.Equal("1E+15", engine.Snapshot.DisplayText);
        Assert.Equal("1E+15", engine.Snapshot.ClipboardText);

        engine.ClearAll();
        engine.Enter("1").Press(BinaryOperator.Divide).Enter("100000000000").Equals();
        Assert.Equal("1E-11", engine.Snapshot.DisplayText);

        engine.DisplayOptions = new CalculatorDisplayOptions { Precision = 12, UseThousandsSeparator = true };
        Assert.Equal("0.00000000001", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void MultipleDecimalSeparators_AreIgnored()
    {
        var (engine, _) = Create();
        engine.Enter("1.2.3.4");
        Assert.Equal("1.234", engine.Snapshot.DisplayText);
        Assert.Equal("1.234", engine.Snapshot.RawEntry);

        engine.ClearAll();
        engine.InputDecimalPoint();
        engine.Enter("5");
        Assert.Equal("0.5", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void Entry_KeepsTrailingPointAndZeros()
    {
        var (engine, _) = Create();
        engine.Enter("12.");
        Assert.Equal("12.", engine.Snapshot.DisplayText);
        engine.Enter("50");
        Assert.Equal("12.50", engine.Snapshot.DisplayText);

        engine.Equals();
        Assert.Equal("12.5", engine.Snapshot.DisplayText);
        Assert.Equal("12.5", engine.Snapshot.ClipboardText);
        Assert.Equal("12.5", engine.Snapshot.RawEntry);
    }

    [Fact]
    public void LeadingZeros_AreReplaced()
    {
        var (engine, _) = Create();
        engine.Enter("00005");
        Assert.Equal("5", engine.Snapshot.DisplayText);

        engine.ClearAll();
        engine.Enter("00.05");
        Assert.Equal("0.05", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void Input_IsLimitedToTwentyEightDigits()
    {
        var (engine, _) = Create();
        engine.Enter(new string('9', 40));

        Assert.Equal(28, engine.Snapshot.RawEntry.Length);
        Assert.Equal(new string('9', 28), engine.Snapshot.RawEntry);

        engine.Press(BinaryOperator.Add).Enter("1").Equals();
        Assert.Equal("10000000000000000000000000000", engine.Snapshot.RawEntry);
        Assert.Equal("1E+28", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void InvalidDigitInput_IsIgnored()
    {
        var (engine, _) = Create();
        engine.InputDigit(-1);
        engine.InputDigit(10);
        Assert.Equal("0", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void Backspace_EditsEntriesAndComputedResults()
    {
        var (engine, _) = Create();
        engine.Enter("123");
        engine.Backspace();
        Assert.Equal("12", engine.Snapshot.DisplayText);
        engine.Backspace();
        Assert.Equal("1", engine.Snapshot.DisplayText);
        engine.Backspace();
        Assert.Equal("0", engine.Snapshot.DisplayText);
        engine.Backspace();
        Assert.Equal("0", engine.Snapshot.DisplayText);

        engine.Enter("0.5");
        engine.Backspace();
        Assert.Equal("0.", engine.Snapshot.DisplayText);
        engine.Backspace();
        Assert.Equal("0", engine.Snapshot.DisplayText);

        engine.Enter("12").ToggleSign();
        Assert.Equal("−12", engine.Snapshot.DisplayText);
        engine.Backspace();
        Assert.Equal("−1", engine.Snapshot.DisplayText);
        engine.Backspace();
        Assert.Equal("0", engine.Snapshot.DisplayText);

        engine.Enter("12").Press(BinaryOperator.Add).Enter("12").Equals();
        Assert.Equal("24", engine.Snapshot.DisplayText);
        engine.Backspace();
        Assert.Equal("2", engine.Snapshot.DisplayText);
        Assert.True(engine.Snapshot.IsEntering);
        Assert.Empty(engine.Snapshot.SecondaryText);
        engine.Enter("5");
        Assert.Equal("25", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void Backspace_OnComputedResultWithDecimal_EditsResult()
    {
        var (engine, _) = Create();
        engine.Enter("1").Press(BinaryOperator.Divide).Enter("2").Equals();
        Assert.Equal("0.5", engine.Snapshot.DisplayText);
        engine.Backspace();
        Assert.Equal("0.", engine.Snapshot.DisplayText);
        engine.Enter("25");
        Assert.Equal("0.25", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void Backspace_WhileAwaitingSecondOperand_IsIgnored()
    {
        var (engine, _) = Create();
        engine.Enter("5").Press(BinaryOperator.Add);
        engine.Backspace();
        Assert.Equal("5", engine.Snapshot.DisplayText);
        Assert.Equal("5 +", engine.Snapshot.SecondaryText);
        Assert.False(engine.Snapshot.IsEntering);
    }

    [Fact]
    public void Backspace_OnPercentOperand_ClearsPercentOverride()
    {
        var (engine, _) = Create();
        engine.Enter("200").Press(BinaryOperator.Add).Enter("10").Percent();
        Assert.Equal("20", engine.Snapshot.DisplayText);
        Assert.Equal("200 + 10%", engine.Snapshot.SecondaryText);

        engine.Backspace();
        Assert.Equal("2", engine.Snapshot.DisplayText);
        Assert.Equal("200 + 2", engine.Snapshot.SecondaryText);

        engine.Equals();
        Assert.Equal("202", engine.Snapshot.DisplayText);
        Assert.Equal("200 + 2 =", engine.Snapshot.SecondaryText);
    }

    [Fact]
    public void Backspace_AfterError_RecoversToZero()
    {
        var (engine, _) = Create();
        engine.Enter("8").Press(BinaryOperator.Divide).Enter("0").Equals();
        Assert.True(engine.Snapshot.IsError);

        engine.Backspace();
        Assert.False(engine.Snapshot.IsError);
        Assert.Equal("0", engine.Snapshot.DisplayText);
        Assert.Empty(engine.Snapshot.SecondaryText);
    }

    [Fact]
    public void ClearEntry_ClearsSecondOperandAndKeepsPendingOperation()
    {
        var (engine, _) = Create();
        engine.Enter("5").Press(BinaryOperator.Add).Enter("3");
        engine.ClearEntry();
        Assert.Equal("0", engine.Snapshot.DisplayText);
        Assert.Equal("5 + 0", engine.Snapshot.SecondaryText);

        engine.Enter("4").Equals();
        Assert.Equal("9", engine.Snapshot.DisplayText);
        Assert.Equal("5 + 4 =", engine.Snapshot.SecondaryText);
    }

    [Fact]
    public void ClearEntry_ClearsResultAndRepeatContext()
    {
        var (engine, _) = Create();
        engine.Enter("5").Press(BinaryOperator.Add).Enter("2").Equals();
        engine.ClearEntry();

        Assert.Equal("0", engine.Snapshot.DisplayText);
        Assert.Empty(engine.Snapshot.SecondaryText);
        engine.Equals();
        Assert.Equal("0", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void ClearAll_ResetsCalculationButKeepsMemory()
    {
        var (engine, _) = Create();
        engine.Enter("42").MemoryStore();
        engine.Enter("5").Press(BinaryOperator.Add).Enter("3").Equals();
        engine.ClearAll();

        Assert.Equal("0", engine.Snapshot.DisplayText);
        Assert.Empty(engine.Snapshot.SecondaryText);
        Assert.Null(engine.Snapshot.PendingOperator);
        Assert.True(engine.Snapshot.HasMemory);
        Assert.Equal(42m, engine.Snapshot.MemoryValue);
        engine.Equals();
        Assert.Equal("0", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void OperatorAfterEquals_StartsANewExpressionFromTheResult()
    {
        var (engine, history) = Create();
        engine.Enter("2").Press(BinaryOperator.Add).Enter("3").Equals();
        engine.Press(BinaryOperator.Multiply).Enter("4").Equals();

        Assert.Equal("20", engine.Snapshot.DisplayText);
        Assert.Equal("5 × 4 =", engine.Snapshot.SecondaryText);
        Assert.Equal(2, history.Count);
        Assert.Equal("5 × 4 =", history[1].Expression);
    }

    [Fact]
    public void ToggleSign_ChangesEntryAndNeverCreatesNegativeZero()
    {
        var (engine, _) = Create();
        engine.ToggleSign();
        Assert.Equal("0", engine.Snapshot.DisplayText);

        engine.Enter("5").ToggleSign();
        Assert.Equal("−5", engine.Snapshot.DisplayText);
        engine.ToggleSign();
        Assert.Equal("5", engine.Snapshot.DisplayText);

        engine.ClearAll();
        engine.ToggleSign();
        Assert.Equal("0", engine.Snapshot.DisplayText);
        Assert.Equal("0", engine.Snapshot.ClipboardText);
    }

    [Fact]
    public void ToggleSign_WhileAwaitingOperand_StartsNegativeEntry()
    {
        var (engine, _) = Create();
        engine.Enter("5").Press(BinaryOperator.Add).ToggleSign();
        Assert.Equal("−0", engine.Snapshot.DisplayText);
        Assert.Equal("5 + 0", engine.Snapshot.SecondaryText);

        engine.Enter("2");
        Assert.Equal("−2", engine.Snapshot.DisplayText);
        engine.Equals();
        Assert.Equal("3", engine.Snapshot.DisplayText);
        Assert.Equal("5 + −2 =", engine.Snapshot.SecondaryText);
    }

    [Fact]
    public void ToggleSign_WhileAwaitingOperand_TwiceReturnsToPositivePlaceholder()
    {
        var (engine, _) = Create();
        engine.Enter("5").Press(BinaryOperator.Add);
        engine.ToggleSign();
        engine.ToggleSign();
        Assert.Equal("0", engine.Snapshot.DisplayText);
        engine.Enter("2").Equals();
        Assert.Equal("7", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void ToggleSign_OnComputedSecondOperand_NegatesValueAndToken()
    {
        var (engine, _) = Create();
        engine.Enter("5").Press(BinaryOperator.Add).Enter("9").Unary(UnaryOperation.SquareRoot);
        engine.ToggleSign();
        engine.Equals();
        Assert.Equal("2", engine.Snapshot.DisplayText);
        Assert.Equal("5 + −√(9) =", engine.Snapshot.SecondaryText);
    }

    [Fact]
    public void ToggleSign_AfterEquals_NegatesResultAndClearsRepeatContext()
    {
        var (engine, history) = Create();
        engine.Enter("5").Press(BinaryOperator.Add).Enter("2").Equals();
        engine.ToggleSign();

        Assert.Equal("−7", engine.Snapshot.DisplayText);
        Assert.Empty(engine.Snapshot.SecondaryText);
        engine.Equals();
        Assert.Equal("−7", engine.Snapshot.DisplayText);
        Assert.Single(history);
    }

    [Fact]
    public void NegativeZero_FromSubtractionOrMultiplication_IsDisplayedAsZero()
    {
        var (engine, _) = Create();
        engine.Enter("5").Press(BinaryOperator.Subtract).Enter("5").Equals();
        Assert.Equal("0", engine.Snapshot.DisplayText);
        Assert.Equal("0", engine.Snapshot.ClipboardText);
        engine.ToggleSign();
        Assert.Equal("0", engine.Snapshot.DisplayText);

        engine.ClearAll();
        engine.Enter("12").Press(BinaryOperator.Multiply).Enter("0");
        engine.ToggleSign();
        engine.Equals();
        Assert.Equal("0", engine.Snapshot.DisplayText);
        Assert.Equal("0", engine.Snapshot.ClipboardText);
    }

    [Fact]
    public void SquareRoot_OfNegativeNumber_ProducesRecoverableError()
    {
        var (engine, history) = Create();
        engine.Enter("9");
        engine.ToggleSign();
        engine.ApplyUnary(UnaryOperation.SquareRoot);

        Assert.True(engine.Snapshot.IsError);
        Assert.Equal(CalculatorError.NegativeSquareRoot, engine.Snapshot.Error);
        Assert.Equal("Invalid input", engine.Snapshot.DisplayText);
        Assert.Equal("√(−9)", engine.Snapshot.SecondaryText);
        Assert.Contains("negative", engine.Snapshot.ErrorDetail, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(history);

        engine.InputDigit(4);
        Assert.False(engine.Snapshot.IsError);
        Assert.Equal("4", engine.Snapshot.DisplayText);
        Assert.Empty(engine.Snapshot.SecondaryText);
    }

    [Fact]
    public void SquareRoot_OfNegativeSecondOperand_ReportsChainExpression()
    {
        var (engine, _) = Create();
        engine.Enter("5").Press(BinaryOperator.Add).Enter("9");
        engine.ToggleSign();
        engine.ApplyUnary(UnaryOperation.SquareRoot);
        Assert.True(engine.Snapshot.IsError);
        Assert.Equal("5 + √(−9)", engine.Snapshot.SecondaryText);
    }

    [Fact]
    public void DivisionByZero_ProducesRecoverableError()
    {
        var (engine, history) = Create();
        engine.Enter("8").Press(BinaryOperator.Divide).Enter("0").Equals();

        Assert.True(engine.Snapshot.IsError);
        Assert.Equal(CalculatorError.DivisionByZero, engine.Snapshot.Error);
        Assert.Equal("Cannot divide by zero", engine.Snapshot.DisplayText);
        Assert.Equal("8 ÷ 0 =", engine.Snapshot.SecondaryText);
        Assert.NotEmpty(engine.Snapshot.ErrorDetail);
        Assert.Null(engine.Snapshot.PendingOperator);
        Assert.Empty(history);
        Assert.Equal(string.Empty, engine.Snapshot.ClipboardText);
    }

    [Fact]
    public void DivisionByZero_DuringChain_ReportsErrorWithoutEquals()
    {
        var (engine, _) = Create();
        engine.Enter("8").Press(BinaryOperator.Divide).Enter("0").Press(BinaryOperator.Multiply);
        Assert.True(engine.Snapshot.IsError);
        Assert.Equal("8 ÷ 0", engine.Snapshot.SecondaryText);
    }

    [Fact]
    public void ErrorState_IgnoresOperationsUntilRecovered()
    {
        var (engine, history) = Create();
        engine.Enter("8").Press(BinaryOperator.Divide).Enter("0").Equals();

        engine.Press(BinaryOperator.Add);
        engine.Equals();
        engine.Unary(UnaryOperation.SquareRoot);
        engine.Percent();
        engine.ToggleSign();
        engine.MemoryAdd();
        engine.MemoryStore();
        engine.MemoryRecall();
        Assert.True(engine.Snapshot.IsError);
        Assert.Equal("Cannot divide by zero", engine.Snapshot.DisplayText);
        Assert.Empty(history);

        engine.InputDigit(2);
        Assert.False(engine.Snapshot.IsError);
        Assert.Equal("2", engine.Snapshot.DisplayText);
        Assert.Equal("2", engine.Snapshot.ClipboardText);
    }

    [Fact]
    public void ErrorState_RecoveredByClearAndClearEntry()
    {
        var (engine, _) = Create();
        engine.Enter("8").Press(BinaryOperator.Divide).Enter("0").Equals();
        engine.ClearAll();
        Assert.False(engine.Snapshot.IsError);
        Assert.Equal("0", engine.Snapshot.DisplayText);

        engine.Enter("8").Press(BinaryOperator.Divide).Enter("0").Equals();
        engine.ClearEntry();
        Assert.False(engine.Snapshot.IsError);
        Assert.Equal("0", engine.Snapshot.DisplayText);
        Assert.Empty(engine.Snapshot.SecondaryText);
    }

    [Fact]
    public void Reciprocal_OfZero_ProducesDivisionByZeroError()
    {
        var (engine, _) = Create();
        engine.Enter("0").Unary(UnaryOperation.Reciprocal);
        Assert.True(engine.Snapshot.IsError);
        Assert.Equal(CalculatorError.DivisionByZero, engine.Snapshot.Error);
        Assert.Equal("1/(0)", engine.Snapshot.SecondaryText);

        engine.ClearAll();
        engine.Enter("5").Press(BinaryOperator.Add).Enter("0").Unary(UnaryOperation.Reciprocal);
        Assert.True(engine.Snapshot.IsError);
        Assert.Equal("5 + 1/(0)", engine.Snapshot.SecondaryText);
    }

    [Fact]
    public void Overflow_FromSquare_IsRecoverable()
    {
        var (engine, history) = Create();
        engine.Enter("10000000000000000").Unary(UnaryOperation.Square);

        Assert.True(engine.Snapshot.IsError);
        Assert.Equal(CalculatorError.Overflow, engine.Snapshot.Error);
        Assert.Equal("Overflow", engine.Snapshot.DisplayText);
        Assert.Equal("(10,000,000,000,000,000)²", engine.Snapshot.SecondaryText);
        Assert.Empty(history);

        engine.Enter("3");
        Assert.Equal("3", engine.Snapshot.DisplayText);
        Assert.False(engine.Snapshot.IsError);
    }

    [Fact]
    public void Overflow_FromLargeMultiplication_IsRecoverable()
    {
        var (engine, history) = Create();
        engine.Enter("100000000000000").Press(BinaryOperator.Multiply).Enter("1000000000000000").Equals();

        Assert.Equal(CalculatorError.Overflow, engine.Snapshot.Error);
        Assert.Equal("Overflow", engine.Snapshot.DisplayText);
        Assert.Equal("100,000,000,000,000 × 1,000,000,000,000,000 =", engine.Snapshot.SecondaryText);
        Assert.Empty(history);

        engine.ClearAll();
        engine.Enter("2").Press(BinaryOperator.Add).Enter("2").Equals();
        Assert.Equal("4", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void Overflow_OnRepeatedEquals_IsRecoverable()
    {
        var (engine, _) = Create();
        engine.Enter("1000000000000").Press(BinaryOperator.Multiply).Enter("1000000000").Equals();
        Assert.Equal(1_000_000_000_000_000_000_000m, engine.Snapshot.DisplayValue);

        for (int i = 0; i < 3; i++)
        {
            engine.Equals();
        }

        Assert.Equal(CalculatorError.Overflow, engine.Snapshot.Error);
        engine.InputDigit(7);
        Assert.Equal("7", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void Underflow_FromDivision_IsReported()
    {
        var (engine, history) = Create();
        engine.Enter("0.00000000000000000001").Press(BinaryOperator.Divide).Enter("100000000000000000000").Equals();

        Assert.True(engine.Snapshot.IsError);
        Assert.Equal(CalculatorError.Underflow, engine.Snapshot.Error);
        Assert.Equal("Result too small", engine.Snapshot.DisplayText);
        Assert.Contains("too small", engine.Snapshot.ErrorDetail, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(history);
    }

    [Fact]
    public void Underflow_FromMultiplication_AndPercent_IsReported()
    {
        var (engine, _) = Create();
        engine.Enter("0.00000000000000000001").Press(BinaryOperator.Multiply).Enter("0.00000000000000000001").Equals();
        Assert.Equal(CalculatorError.Underflow, engine.Snapshot.Error);

        engine.ClearAll();
        engine.Enter("0.000000000000000000000000001").Percent();
        Assert.Equal(CalculatorError.Underflow, engine.Snapshot.Error);
        engine.Enter("5");
        Assert.Equal("5", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void VerySmallRepresentableResult_IsShownInScientificNotation()
    {
        var (engine, _) = Create();
        engine.Enter("1").Press(BinaryOperator.Divide).Enter("1000000000000000000000000000").Equals();

        Assert.False(engine.Snapshot.IsError);
        Assert.Equal("1E-27", engine.Snapshot.DisplayText);
        Assert.Equal("1E-27", engine.Snapshot.ClipboardText);
        Assert.Equal(1e-27m, engine.Snapshot.DisplayValue);
    }

    [Fact]
    public void ZeroTimesNegativeNumber_IsZeroNotNegativeZero()
    {
        var (engine, _) = Create();
        engine.Enter("0").Press(BinaryOperator.Multiply).Enter("-5").Equals();
        Assert.Equal("0", engine.Snapshot.DisplayText);
        Assert.Equal("0", engine.Snapshot.ClipboardText);
        Assert.Equal(0m, engine.Snapshot.DisplayValue);
    }

    [Fact]
    public void PastedValue_ReplacesCurrentEntryAndRecoversFromError()
    {
        var (engine, _) = Create();
        engine.Enter("12");
        engine.InputPastedValue(1234.5m);
        Assert.Equal("1,234.5", engine.Snapshot.DisplayText);
        Assert.Equal(1234.5m, engine.Snapshot.DisplayValue);
        Assert.False(engine.Snapshot.IsEntering);

        engine.Enter("8").Press(BinaryOperator.Divide).Enter("0").Equals();
        Assert.True(engine.Snapshot.IsError);
        engine.InputPastedValue(7m);
        Assert.False(engine.Snapshot.IsError);
        Assert.Equal("7", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void PastedValue_AfterOperator_BecomesSecondOperand()
    {
        var (engine, _) = Create();
        engine.Enter("5").Press(BinaryOperator.Add);
        engine.InputPastedValue(3.5m);
        Assert.Equal("3.5", engine.Snapshot.DisplayText);
        Assert.Equal("5 + 3.5", engine.Snapshot.SecondaryText);

        engine.Equals();
        Assert.Equal("8.5", engine.Snapshot.DisplayText);
        Assert.Equal("5 + 3.5 =", engine.Snapshot.SecondaryText);
    }

    [Fact]
    public void UseHistoryValue_ClearsPendingOperationAndExpression()
    {
        var (engine, history) = Create();
        engine.Enter("5").Press(BinaryOperator.Add).Enter("2");
        engine.UseHistoryValue(9m);

        Assert.Equal("9", engine.Snapshot.DisplayText);
        Assert.Empty(engine.Snapshot.SecondaryText);
        Assert.Null(engine.Snapshot.PendingOperator);
        Assert.False(engine.Snapshot.IsEntering);

        engine.Equals();
        Assert.Equal("9", engine.Snapshot.DisplayText);
        Assert.Empty(history);

        engine.Enter("3");
        Assert.Equal("3", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void UseHistoryValue_RecoversFromError()
    {
        var (engine, _) = Create();
        engine.Enter("8").Press(BinaryOperator.Divide).Enter("0").Equals();
        engine.UseHistoryValue(-12.5m);
        Assert.False(engine.Snapshot.IsError);
        Assert.Equal("−12.5", engine.Snapshot.DisplayText);
        Assert.Equal("-12.5", engine.Snapshot.ClipboardText);
    }

    [Fact]
    public void DisplayOptions_NullOrOutOfRange_AreNormalized()
    {
        var engine = new CalculatorEngine
        {
            DisplayOptions = new CalculatorDisplayOptions { Precision = 99, UseThousandsSeparator = false }
        };
        Assert.Equal(12, engine.DisplayOptions.Precision);
        Assert.False(engine.DisplayOptions.UseThousandsSeparator);

        engine.DisplayOptions = null!;
        Assert.Equal(CalculatorDisplayOptions.Default, engine.DisplayOptions);
    }
}
