using Numera.Core.Models;
using Numera.Core.Services;

namespace Numera.Tests;

public class MemoryServiceTests
{
    [Fact]
    public void Load_MissingFile_IsEmpty()
    {
        using var temp = new TempDirectory();
        MemoryState state = new MemoryService(temp.Path).Load();
        Assert.False(state.HasValue);
        Assert.Equal(0m, state.Value);
    }

    [Theory]
    [InlineData("42")]
    [InlineData("0")]
    [InlineData("-123.45")]
    [InlineData("0.0000000000000000000000000001")]
    public void SaveAndLoad_RoundTripsValuesIncludingZeroAndNegativeDecimals(string value)
    {
        using var temp = new TempDirectory();
        decimal expected = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        var service = new MemoryService(temp.Path);

        StorageResult result = service.Save(new MemoryState { HasValue = true, Value = expected });
        Assert.True(result.Success, result.Message);

        MemoryState loaded = new MemoryService(temp.Path).Load();
        Assert.True(loaded.HasValue);
        Assert.Equal(expected, loaded.Value);
    }

    [Fact]
    public void Save_WithoutValue_ClearsFile()
    {
        using var temp = new TempDirectory();
        var service = new MemoryService(temp.Path);
        service.Save(new MemoryState { HasValue = true, Value = 9m });
        Assert.True(File.Exists(service.MemoryFilePath));

        StorageResult result = service.Save(MemoryState.Empty());

        Assert.True(result.Success);
        Assert.False(File.Exists(service.MemoryFilePath));
        Assert.False(service.Load().HasValue);
    }

    [Fact]
    public void Clear_RemovesFileAndMissingFileIsOk()
    {
        using var temp = new TempDirectory();
        var service = new MemoryService(temp.Path);
        service.Save(new MemoryState { HasValue = true, Value = 9m });

        Assert.True(service.Clear().Success);
        Assert.False(File.Exists(service.MemoryFilePath));
        Assert.False(service.Load().HasValue);
        Assert.True(service.Clear().Success);
    }

    [Theory]
    [InlineData("{ broken")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{ \"hasValue\": \"yes\", \"value\": 3 }")]
    public void Load_MalformedFile_QuarantinesAndReturnsEmpty(string content)
    {
        using var temp = new TempDirectory();
        var service = new MemoryService(temp.Path);
        File.WriteAllText(service.MemoryFilePath, content);

        MemoryState loaded = service.Load();

        Assert.False(loaded.HasValue);
        Assert.Equal(0m, loaded.Value);
        Assert.Single(Directory.GetFiles(temp.Path, "memory.json.corrupt-*"));
        Assert.False(File.Exists(service.MemoryFilePath));
    }

    [Fact]
    public void Load_EmptyObject_IsEmptyMemory()
    {
        using var temp = new TempDirectory();
        var service = new MemoryService(temp.Path);
        File.WriteAllText(service.MemoryFilePath, "{}");

        MemoryState loaded = service.Load();

        Assert.False(loaded.HasValue);
        Assert.Equal(0m, loaded.Value);
    }

    [Fact]
    public void Save_InvalidObject_FailsGracefully()
    {
        using var temp = new TempDirectory();
        var service = new MemoryService(temp.Path);

        StorageResult result = service.Save(null!);

        Assert.False(result.Success);
    }

    [Fact]
    public void Save_WhenDiskIsBlocked_FailsGracefully()
    {
        using var temp = new TempDirectory();
        string blocker = Path.Combine(temp.Path, "blocker");
        File.WriteAllText(blocker, "x");
        var service = new MemoryService(Path.Combine(blocker, "nested"));

        StorageResult result = service.Save(new MemoryState { HasValue = true, Value = 1m });

        Assert.False(result.Success);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));
    }

    [Fact]
    public void Save_Zero_PersistsHasValueTrue()
    {
        using var temp = new TempDirectory();
        var service = new MemoryService(temp.Path);
        service.Save(new MemoryState { HasValue = true, Value = 0m });

        string json = File.ReadAllText(service.MemoryFilePath);
        Assert.Contains("\"hasValue\": true", json);
        MemoryState loaded = service.Load();
        Assert.True(loaded.HasValue);
        Assert.Equal(0m, loaded.Value);
    }
}
