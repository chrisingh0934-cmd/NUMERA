namespace Numera.Core.Calculations;

/// <summary>Decimal arithmetic helpers that are not supplied by System.Decimal.</summary>
public static class DecimalMath
{
    /// <summary>
    /// Returns the square root of a non-negative decimal using Newton-Raphson iteration at decimal precision.
    /// This is an approximate function; the display rounds the result according to the display precision setting.
    /// </summary>
    public static decimal Sqrt(decimal value)
    {
        if (value < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "The square root of a negative number is not defined.");
        }

        if (value == 0m)
        {
            return 0m;
        }

        decimal guess = (decimal)Math.Sqrt((double)value);
        if (guess == 0m)
        {
            guess = 1e-14m;
        }

        for (int i = 0; i < 64; i++)
        {
            decimal next = (guess + value / guess) / 2m;
            if (next == guess)
            {
                break;
            }

            guess = next;
        }

        return guess;
    }
}
