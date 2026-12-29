using Numera.Core.Models;

namespace Numera.Core.Calculations;

public enum BinaryOperator
{
    Add,
    Subtract,
    Multiply,
    Divide
}

public enum UnaryOperation
{
    SquareRoot,
    Square,
    Reciprocal
}

public enum CalculatorError
{
    None,
    DivisionByZero,
    NegativeSquareRoot,
    Overflow,
    Underflow,
    InvalidInput
}

public sealed record CalculatorDisplayOptions
{
    public static CalculatorDisplayOptions Default { get; } = new();

    public int Precision { get; init; } = DisplayPrecision.Default;

    public bool UseThousandsSeparator { get; init; } = true;

    public CalculatorDisplayOptions Normalize()
    {
        return this with { Precision = DisplayPrecision.Normalize(Precision) };
    }
}

public sealed record CalculatorSnapshot
{
    public string DisplayText { get; init; } = "0";

    public string SecondaryText { get; init; } = string.Empty;

    /// <summary>Culture-invariant, ungrouped text suitable for the clipboard. Empty while an error is shown.</summary>
    public string ClipboardText { get; init; } = "0";

    public decimal DisplayValue { get; init; }

    public string RawEntry { get; init; } = "0";

    public bool IsEntering { get; init; }

    public bool IsError { get; init; }

    public CalculatorError Error { get; init; }

    public string ErrorMessage { get; init; } = string.Empty;

    public string ErrorDetail { get; init; } = string.Empty;

    public BinaryOperator? PendingOperator { get; init; }

    public bool HasMemory { get; init; }

    public decimal MemoryValue { get; init; }

    public string MemoryText { get; init; } = string.Empty;
}

public sealed class CalculationCompletedEventArgs : EventArgs
{
    public CalculationCompletedEventArgs(string expression, decimal result)
    {
        Expression = expression;
        Result = result;
    }

    /// <summary>The complete expression, including the trailing "=" (for example, "200 + 10% =").</summary>
    public string Expression { get; }

    public decimal Result { get; }
}

internal enum BinaryOutcome
{
    Success,
    DivisionByZero,
    Overflow,
    Underflow
}

internal enum UnaryOutcome
{
    Success,
    DivisionByZero,
    NegativeSquareRoot,
    Overflow,
    Underflow
}
