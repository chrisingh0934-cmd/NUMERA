using Numera.Core.Calculations;

namespace Numera.Tests;

public class CalculatorMemoryTests
{
    private static (CalculatorEngine Engine, List<CalculationCompletedEventArgs> History) Create()
    {
        var engine = new CalculatorEngine();
        var history = new List<CalculationCompletedEventArgs>();
        engine.CalculationCompleted += (_, args) => history.Add(args);
        return (engine, history);
    }

    [Fact]
    public void MemoryStore_SetsIndicatorAndKeepsDisplay()
    {
        var (engine, _) = Create();
        engine.Enter("42").MemoryStore();

        CalculatorSnapshot snapshot = engine.Snapshot;
        Assert.True(snapshot.HasMemory);
        Assert.Equal(42m, snapshot.MemoryValue);
        Assert.Equal("42", snapshot.MemoryText);
        Assert.Equal("42", snapshot.DisplayText);
        Assert.False(snapshot.IsEntering);
    }

    [Fact]
    public void MemoryAdd_SkipsLeadingZero_AfterStore()
    {
        var (engine, _) = Create();
        engine.Enter("12").MemoryStore();
        engine.InputDigit(3);
        Assert.Equal("3", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void MemoryOperations_HandleDecimalsNegativeValuesAndZero()
    {
        var (engine, _) = Create();
        engine.Enter("1.5").MemoryStore();
        Assert.Equal(1.5m, engine.Snapshot.MemoryValue);

        engine.Enter("2.25").MemoryAdd();
        Assert.Equal(3.75m, engine.Snapshot.MemoryValue);
        Assert.Equal("3.75", engine.Snapshot.MemoryText);

        engine.Enter("-5").MemoryAdd();
        Assert.Equal(-1.25m, engine.Snapshot.MemoryValue);

        engine.Enter("0").MemoryAdd();
        Assert.Equal(-1.25m, engine.Snapshot.MemoryValue);
        Assert.True(engine.Snapshot.HasMemory);

        engine.Enter("0.25").MemorySubtract();
        Assert.Equal(-1.5m, engine.Snapshot.MemoryValue);

        engine.ClearAll();
        engine.MemoryRecall();
        Assert.Equal("−1.5", engine.Snapshot.DisplayText);
        Assert.Equal(-1.5m, engine.Snapshot.DisplayValue);
    }

    [Fact]
    public void MemoryStore_Zero_IsAStoredValueWithVisibleIndicator()
    {
        var (engine, _) = Create();
        engine.Enter("0").MemoryStore();

        Assert.True(engine.Snapshot.HasMemory);
        Assert.Equal(0m, engine.Snapshot.MemoryValue);
        Assert.Equal("0", engine.Snapshot.MemoryText);

        engine.Enter("5").MemoryRecall();
        Assert.Equal("0", engine.Snapshot.DisplayText);

        engine.Enter("5").MemoryAdd();
        Assert.Equal(5m, engine.Snapshot.MemoryValue);
    }

    [Fact]
    public void MemoryAddAndSubtract_OnEmptyMemory_StartFromZero()
    {
        var (engine, _) = Create();
        engine.Enter("7").MemoryAdd();
        Assert.True(engine.Snapshot.HasMemory);
        Assert.Equal(7m, engine.Snapshot.MemoryValue);

        engine.ClearAll();
        engine.Enter("3").MemorySubtract();
        Assert.Equal(4m, engine.Snapshot.MemoryValue);
    }

    [Fact]
    public void MemorySubtract_OnEmptyMemory_StoresNegativeValue()
    {
        var (engine, _) = Create();
        engine.Enter("7").MemorySubtract();
        Assert.True(engine.Snapshot.HasMemory);
        Assert.Equal(-7m, engine.Snapshot.MemoryValue);
        Assert.Equal("−7", engine.Snapshot.MemoryText);
    }

    [Fact]
    public void MemoryClear_RemovesIndicatorAndRecallDoesNothing()
    {
        var (engine, _) = Create();
        engine.Enter("9").MemoryStore();
        engine.MemoryClear();

        Assert.False(engine.Snapshot.HasMemory);
        Assert.Equal(0m, engine.Snapshot.MemoryValue);
        Assert.Equal(string.Empty, engine.Snapshot.MemoryText);

        engine.Enter("4");
        engine.MemoryRecall();
        Assert.Equal("4", engine.Snapshot.DisplayText);
    }

    [Fact]
    public void MemoryRecall_InsertedAsSecondOperandWhenOperationIsPending()
    {
        var (engine, _) = Create();
        engine.Enter("3").MemoryStore();
        engine.ClearAll();
        engine.Enter("5").Press(BinaryOperator.Add);

        engine.MemoryRecall();
        Assert.Equal("3", engine.Snapshot.DisplayText);
        Assert.Equal("5 + 3", engine.Snapshot.SecondaryText);

        engine.Equals();
        Assert.Equal("8", engine.Snapshot.DisplayText);
        Assert.Equal("5 + 3 =", engine.Snapshot.SecondaryText);
    }

    [Fact]
    public void MemoryAdd_DuringPendingOperation_CommitsSecondOperand()
    {
        var (engine, _) = Create();
        engine.Enter("5").Press(BinaryOperator.Add).Enter("3");
        engine.MemoryAdd();
        engine.Equals();

        Assert.Equal(8m, engine.Snapshot.DisplayValue);
        Assert.Equal(3m, engine.Snapshot.MemoryValue);
        Assert.Equal("5 + 3 =", engine.Snapshot.SecondaryText);
    }

    [Fact]
    public void MemoryStore_AndRecall_RespectEntrySignAndDecimals()
    {
        var (engine, _) = Create();
        engine.Enter("0.125");
        engine.ToggleSign();
        engine.MemoryStore();
        Assert.Equal(-0.125m, engine.Snapshot.MemoryValue);

        engine.ClearAll();
        engine.MemoryRecall();
        Assert.Equal("−0.125", engine.Snapshot.DisplayText);
        Assert.Equal(-0.125m, engine.Snapshot.DisplayValue);
    }

    [Fact]
    public void MemoryOverflow_ShowsErrorAndKeepsPreviousMemory()
    {
        var (engine, _) = Create();
        engine.Enter("700000000000000").Press(BinaryOperator.Multiply).Enter("100000000000000").Equals();
        Assert.Equal(70_000_000_000_000_000_000_000_000_000m, engine.Snapshot.DisplayValue);

        engine.MemoryStore();
        Assert.Equal(70_000_000_000_000_000_000_000_000_000m, engine.Snapshot.MemoryValue);

        engine.MemoryAdd();
        Assert.True(engine.Snapshot.IsError);
        Assert.Equal(CalculatorError.Overflow, engine.Snapshot.Error);
        Assert.Equal(70_000_000_000_000_000_000_000_000_000m, engine.Snapshot.MemoryValue);
        Assert.True(engine.Snapshot.HasMemory);
    }

    [Fact]
    public void MemoryClear_StillWorksDuringErrorState()
    {
        var (engine, _) = Create();
        engine.Enter("5").MemoryStore();
        engine.Enter("8").Press(BinaryOperator.Divide).Enter("0").Equals();
        Assert.True(engine.Snapshot.IsError);

        engine.MemoryClear();
        Assert.False(engine.Snapshot.HasMemory);
        Assert.True(engine.Snapshot.IsError);
    }

    [Fact]
    public void RestoreMemory_Zero_ShowsIndicator()
    {
        var engine = new CalculatorEngine();
        engine.RestoreMemory(0m);
        Assert.True(engine.Snapshot.HasMemory);
        Assert.Equal(0m, engine.Snapshot.MemoryValue);
        Assert.Equal("0", engine.Snapshot.MemoryText);

        engine.RestoreMemory(-12.75m);
        Assert.Equal(-12.75m, engine.Snapshot.MemoryValue);
    }

    [Fact]
    public void MemoryOperations_DoNotAddHistoryEntries()
    {
        var (engine, history) = Create();
        engine.Enter("42").MemoryStore();
        engine.Enter("8").MemoryAdd();
        engine.MemoryRecall();
        engine.MemorySubtract();
        engine.MemoryClear();

        Assert.Empty(history);
    }
}
