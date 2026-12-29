namespace Numera.Core.Models;

/// <summary>A single completed calculation stored in the local history list.</summary>
public sealed class HistoryEntry
{
    public const int MaxExpressionLength = 512;
    public const int MaxIdLength = 64;

    public string Id { get; set; } = string.Empty;

    public string Expression { get; set; } = string.Empty;

    public decimal Result { get; set; }

    public DateTimeOffset TimestampUtc { get; set; }

    public static HistoryEntry Create(string expression, decimal result, DateTimeOffset timestamp)
    {
        return new HistoryEntry
        {
            Id = Guid.NewGuid().ToString("N"),
            Expression = expression,
            Result = result == 0m ? 0m : result,
            TimestampUtc = timestamp.ToUniversalTime()
        };
    }

    public bool IsValid()
    {
        return !string.IsNullOrWhiteSpace(Id)
            && Id.Length <= MaxIdLength
            && !string.IsNullOrWhiteSpace(Expression)
            && Expression.Length <= MaxExpressionLength
            && TimestampUtc != default;
    }

    public HistoryEntry Clone()
    {
        return new HistoryEntry
        {
            Id = Id,
            Expression = Expression,
            Result = Result,
            TimestampUtc = TimestampUtc
        };
    }
}

/// <summary>Persisted memory register state. Zero is a valid stored value.</summary>
public sealed class MemoryState
{
    public bool HasValue { get; set; }

    public decimal Value { get; set; }

    public static MemoryState Empty()
    {
        return new MemoryState { HasValue = false, Value = 0m };
    }
}
