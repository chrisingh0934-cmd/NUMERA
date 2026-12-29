using Numera.Core.Calculations;

namespace Numera.Tests;

internal static class EngineTestExtensions
{
    /// <summary>Types a decimal number using digit keys, the decimal-point key and (if needed) the sign key.</summary>
    public static CalculatorEngine Enter(this CalculatorEngine engine, string number)
    {
        bool negative = number.StartsWith('-');
        string digits = negative ? number[1..] : number;
        foreach (char character in digits)
        {
            if (character is >= '0' and <= '9')
            {
                engine.InputDigit(character - '0');
            }
            else if (character == '.')
            {
                engine.InputDecimalPoint();
            }
            else
            {
                throw new ArgumentException("Only digits, one leading minus sign and one decimal point are supported.", nameof(number));
            }
        }

        if (negative)
        {
            engine.ToggleSign();
        }

        return engine;
    }

    public static CalculatorEngine Press(this CalculatorEngine engine, BinaryOperator operation)
    {
        engine.ApplyOperator(operation);
        return engine;
    }

    public static CalculatorEngine Equals(this CalculatorEngine engine)
    {
        engine.Equals();
        return engine;
    }

    public static CalculatorEngine Unary(this CalculatorEngine engine, UnaryOperation operation)
    {
        engine.ApplyUnary(operation);
        return engine;
    }

    public static CalculatorEngine Percent(this CalculatorEngine engine)
    {
        engine.ApplyPercent();
        return engine;
    }
}

internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "numera-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
        }
        catch (IOException)
        {
            // Test cleanup is best-effort.
        }
        catch (UnauthorizedAccessException)
        {
            // Test cleanup is best-effort.
        }
    }
}

internal static class TestTimestamps
{
    public static readonly DateTimeOffset Fixed = new(2026, 12, 29, 12, 34, 56, TimeSpan.Zero);
}
