namespace Numera.Core.Models;

/// <summary>Allowed display precision values (maximum fractional digits) and normalization helpers.</summary>
public static class DisplayPrecision
{
    public const int Default = 10;
    public const int Min = 2;
    public const int Max = 12;

    public static readonly IReadOnlyList<int> Values = [2, 4, 6, 8, 10, 12];

    /// <summary>Maps any integer to the nearest supported precision. Ties select the smaller value.</summary>
    public static int Normalize(int value)
    {
        if (Values.Contains(value))
        {
            return value;
        }

        int nearest = Values[0];
        int bestDistance = int.MaxValue;
        foreach (int candidate in Values)
        {
            int distance = Math.Abs(candidate - value);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                nearest = candidate;
            }
        }

        return nearest;
    }
}

/// <summary>Allowed history storage limits and normalization helpers.</summary>
public static class HistoryLimits
{
    public const int Default = 100;

    public static readonly IReadOnlyList<int> Values = [25, 50, 100, 250, 500];

    public static int Normalize(int value)
    {
        if (Values.Contains(value))
        {
            return value;
        }

        int nearest = Values[0];
        int bestDistance = int.MaxValue;
        foreach (int candidate in Values)
        {
            int distance = Math.Abs(candidate - value);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                nearest = candidate;
            }
        }

        return nearest;
    }
}
