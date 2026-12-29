using System.Text;
using System.Text.Json;
using Numera.Core.Calculations;
using Numera.Core.Models;
using Numera.Core.Services;

namespace Numera.Tests;

public class HistoryServiceTests
{
    private static HistoryEntry Entry(string expression, decimal result, int minutesOffset = 0, string? id = null)
    {
        return new HistoryEntry
        {
            Id = id ?? Guid.NewGuid().ToString("N"),
            Expression = expression,
            Result = result,
            TimestampUtc = TestTimestamps.Fixed.AddMinutes(minutesOffset)
        };
    }

    [Fact]
    public void Load_MissingFile_ReturnsEmpty()
    {
        using var temp = new TempDirectory();
        var service = new HistoryService(temp.Path);

        StorageResult result = service.Load(100);

        Assert.True(result.Success);
        Assert.Empty(service.Entries);
    }

    [Fact]
    public void Add_PersistsEntryAndLoadReturnsItNewestFirst()
    {
        using var temp = new TempDirectory();
        var service = new HistoryService(temp.Path);
        service.Load(100);

        HistoryEntry first = Entry("2 + 2 =", 4m);
        HistoryEntry second = Entry("10 − 15 =", -5m, 1);
        Assert.True(service.Add(first, 100).Success);
        Assert.True(service.Add(second, 100).Success);

        Assert.Equal(2, service.Entries.Count);
        Assert.Equal(second.Id, service.Entries[0].Id);
        Assert.Equal(first.Id, service.Entries[1].Id);

        var reloaded = new HistoryService(temp.Path);
        Assert.True(reloaded.Load(100).Success);
        Assert.Equal(2, reloaded.Entries.Count);
        Assert.Equal("10 − 15 =", reloaded.Entries[0].Expression);
        Assert.Equal(-5m, reloaded.Entries[0].Result);
        Assert.Equal(TestTimestamps.Fixed.AddMinutes(1), reloaded.Entries[0].TimestampUtc);
    }

    [Fact]
    public void Add_ConvertsTimestampToUtc()
    {
        using var temp = new TempDirectory();
        var localTime = new DateTimeOffset(2026, 12, 29, 14, 0, 0, TimeSpan.FromHours(5));
        var service = new HistoryService(temp.Path);
        HistoryEntry entry = HistoryEntry.Create("1 + 1 =", 2m, localTime);
        service.Add(entry, 100);

        Assert.Equal(TimeSpan.Zero, service.Entries[0].TimestampUtc.Offset);
        Assert.Equal(new DateTimeOffset(2026, 12, 29, 9, 0, 0, TimeSpan.Zero), service.Entries[0].TimestampUtc);
    }

    [Fact]
    public void Add_EnforcesConfiguredLimit()
    {
        using var temp = new TempDirectory();
        var service = new HistoryService(temp.Path);
        for (int i = 0; i < 30; i++)
        {
            Assert.True(service.Add(Entry($"1 + {i} =", i + 1, i), 25).Success);
        }

        Assert.Equal(25, service.Entries.Count);
        Assert.Equal("1 + 29 =", service.Entries[0].Expression);
        Assert.Equal("1 + 5 =", service.Entries[^1].Expression);

        var reloaded = new HistoryService(temp.Path);
        reloaded.Load(25);
        Assert.Equal(25, reloaded.Entries.Count);
        Assert.Equal("1 + 29 =", reloaded.Entries[0].Expression);
    }

    [Fact]
    public void Add_NormalizesLimitAndAcceptsLargeLimit()
    {
        using var temp = new TempDirectory();
        var service = new HistoryService(temp.Path);
        for (int i = 0; i < 30; i++)
        {
            service.Add(Entry($"1 + {i} =", i + 1, i), 500);
        }

        Assert.Equal(30, service.Entries.Count);
        Assert.True(service.ApplyLimit(25).Success);
        Assert.Equal(25, service.Entries.Count);
        Assert.Equal("1 + 29 =", service.Entries[0].Expression);

        var reloaded = new HistoryService(temp.Path);
        reloaded.Load(500);
        Assert.Equal(25, reloaded.Entries.Count);
    }

    [Fact]
    public void Add_InvalidEntries_AreRejected()
    {
        using var temp = new TempDirectory();
        var service = new HistoryService(temp.Path);

        Assert.False(service.Add(null!, 100).Success);
        Assert.False(service.Add(new HistoryEntry { Id = "", Expression = "1 + 1 =", Result = 2, TimestampUtc = TestTimestamps.Fixed }, 100).Success);
        Assert.False(service.Add(new HistoryEntry { Id = "x", Expression = "  ", Result = 2, TimestampUtc = TestTimestamps.Fixed }, 100).Success);
        Assert.False(service.Add(new HistoryEntry { Id = "x", Expression = "1 + 1 =", Result = 2, TimestampUtc = default }, 100).Success);
        Assert.False(service.Add(new HistoryEntry { Id = new string('a', 100), Expression = "1 + 1 =", Result = 2, TimestampUtc = TestTimestamps.Fixed }, 100).Success);
        Assert.False(service.Add(new HistoryEntry { Id = "x", Expression = new string('a', 600), Result = 2, TimestampUtc = TestTimestamps.Fixed }, 100).Success);
        Assert.Empty(service.Entries);

        HistoryEntry valid = Entry("1 + 1 =", 2m, id: "same-id");
        Assert.True(service.Add(valid, 100).Success);
        Assert.False(service.Add(Entry("3 + 3 =", 6m, id: "same-id"), 100).Success);
        Assert.Single(service.Entries);
    }

    [Fact]
    public void Delete_RemovesEntryAndPersists()
    {
        using var temp = new TempDirectory();
        var service = new HistoryService(temp.Path);
        HistoryEntry first = Entry("1 + 1 =", 2m);
        HistoryEntry second = Entry("2 + 2 =", 4m, 1);
        service.Add(first, 100);
        service.Add(second, 100);

        Assert.True(service.Delete(first.Id).Success);
        Assert.Single(service.Entries);
        Assert.Equal(second.Id, service.Entries[0].Id);

        Assert.False(service.Delete("missing").Success);

        var reloaded = new HistoryService(temp.Path);
        reloaded.Load(100);
        Assert.Single(reloaded.Entries);
        Assert.Equal(second.Id, reloaded.Entries[0].Id);
    }

    [Fact]
    public void Clear_RemovesEntriesAndPersistedFile()
    {
        using var temp = new TempDirectory();
        var service = new HistoryService(temp.Path);
        service.Add(Entry("1 + 1 =", 2m), 100);
        Assert.True(File.Exists(service.HistoryFilePath));

        Assert.True(service.Clear().Success);
        Assert.Empty(service.Entries);
        Assert.False(File.Exists(service.HistoryFilePath));

        var reloaded = new HistoryService(temp.Path);
        reloaded.Load(100);
        Assert.Empty(reloaded.Entries);
        Assert.True(service.Clear().Success);
    }

    [Fact]
    public void PersistenceDisabled_KeepsSessionHistoryButDeletesAndSkipsFile()
    {
        using var temp = new TempDirectory();
        var persistent = new HistoryService(temp.Path);
        persistent.Add(Entry("1 + 1 =", 2m), 100);
        Assert.True(File.Exists(persistent.HistoryFilePath));

        var sessionOnly = new HistoryService(temp.Path, persistenceEnabled: false);
        Assert.True(sessionOnly.Load(100).Success);
        Assert.Empty(sessionOnly.Entries);
        Assert.False(File.Exists(sessionOnly.HistoryFilePath));

        Assert.True(sessionOnly.Add(Entry("3 × 3 =", 9m), 100).Success);
        Assert.Single(sessionOnly.Entries);
        Assert.False(File.Exists(sessionOnly.HistoryFilePath));

        // Deleting a nonexistent entry still fails, but deleting the session entry works without touching disk.
        Assert.False(sessionOnly.Delete("missing").Success);
        Assert.True(Directory.Exists(temp.Path));

        // Re-enabling persistence writes the current session entries.
        Assert.True(sessionOnly.SetPersistenceEnabled(true).Success);
        Assert.True(File.Exists(sessionOnly.HistoryFilePath));

        // Disabling again removes the file while keeping the in-memory list.
        Assert.True(sessionOnly.SetPersistenceEnabled(false).Success);
        Assert.False(File.Exists(sessionOnly.HistoryFilePath));
        Assert.Single(sessionOnly.Entries);
    }

    [Fact]
    public void PersistenceDisabled_DeleteAndClearDoNotWriteFile()
    {
        using var temp = new TempDirectory();
        var service = new HistoryService(temp.Path, persistenceEnabled: false);
        HistoryEntry entry = Entry("5 − 2 =", 3m);
        service.Add(entry, 100);

        Assert.True(service.Delete(entry.Id).Success);
        Assert.Empty(service.Entries);
        Assert.False(File.Exists(service.HistoryFilePath));

        service.Add(Entry("4 ÷ 2 =", 2m), 100);
        Assert.True(service.Clear().Success);
        Assert.False(File.Exists(service.HistoryFilePath));
    }

    [Fact]
    public void Load_CorruptJson_QuarantinesAndFailsGracefully()
    {
        using var temp = new TempDirectory();
        var service = new HistoryService(temp.Path);
        File.WriteAllText(service.HistoryFilePath, "{ broken json !!!");

        StorageResult result = service.Load(100);

        Assert.False(result.Success);
        Assert.Empty(service.Entries);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));
        Assert.Single(Directory.GetFiles(temp.Path, "history.json.corrupt-*"));
        Assert.False(File.Exists(service.HistoryFilePath));
    }

    [Fact]
    public void Load_NonArrayRoot_QuarantinesAndReturnsEmpty()
    {
        using var temp = new TempDirectory();
        var service = new HistoryService(temp.Path);
        File.WriteAllText(service.HistoryFilePath, "{ \"entries\": [] }");

        StorageResult result = service.Load(100);

        Assert.False(result.Success);
        Assert.Empty(service.Entries);
        Assert.Single(Directory.GetFiles(temp.Path, "history.json.corrupt-*"));
    }

    [Fact]
    public void Load_SkipsMalformedRecordsAndKeepsValidEntries()
    {
        using var temp = new TempDirectory();
        var service = new HistoryService(temp.Path);
        string json = """
        [
          { "id": "good-1", "expression": "2 + 2 =", "result": 4, "timestampUtc": "2026-12-29T12:00:00+00:00" },
          null,
          "not an object",
          { "id": "", "expression": "bad id", "result": 1, "timestampUtc": "2026-12-29T12:00:00+00:00" },
          { "id": "no-expression", "expression": "", "result": 1, "timestampUtc": "2026-12-29T12:00:00+00:00" },
          { "id": "no-timestamp", "expression": "1 + 1 =", "result": 2 },
          { "id": "bad-result-type", "expression": "1 + 1 =", "result": "two", "timestampUtc": "2026-12-29T12:00:00+00:00" },
          { "id": "bad-timestamp", "expression": "1 + 1 =", "result": 2, "timestampUtc": "yesterday" },
          { "id": "good-2", "expression": "3 × 3 =", "result": 9, "timestampUtc": "2026-12-29T12:01:00+00:00" }
        ]
        """;
        File.WriteAllText(service.HistoryFilePath, json);

        StorageResult result = service.Load(100);

        Assert.True(result.Success);
        Assert.Equal(2, service.Entries.Count);
        Assert.Equal("good-1", service.Entries[0].Id);
        Assert.Equal("good-2", service.Entries[1].Id);
        Assert.True(File.Exists(service.HistoryFilePath));
    }

    [Fact]
    public void Load_OutOfRangeResultInOneRecord_DoesNotDiscardOtherRecords()
    {
        using var temp = new TempDirectory();
        var service = new HistoryService(temp.Path);
        string json = """
        [
          { "id": "too-big", "expression": "big", "result": 792281625142643375935439503350, "timestampUtc": "2026-12-29T12:00:00+00:00" },
          { "id": "ok", "expression": "1 + 1 =", "result": 2, "timestampUtc": "2026-12-29T12:00:00+00:00" }
        ]
        """;
        File.WriteAllText(service.HistoryFilePath, json);

        StorageResult result = service.Load(100);

        Assert.True(result.Success);
        Assert.Single(service.Entries);
        Assert.Equal("ok", service.Entries[0].Id);
    }

    [Fact]
    public void Load_EmptyFile_QuarantinesAndFailsGracefully()
    {
        using var temp = new TempDirectory();
        var service = new HistoryService(temp.Path);
        File.WriteAllText(service.HistoryFilePath, "");

        StorageResult result = service.Load(100);

        Assert.False(result.Success);
        Assert.Empty(service.Entries);
        Assert.Single(Directory.GetFiles(temp.Path, "history.json.corrupt-*"));
    }

    [Fact]
    public void BuildCsv_IncludesHeaderRowsEscapingAndInvariantResults()
    {
        var entries = new List<HistoryEntry>
        {
            new() { Id = "1", Expression = "1,000 + 2 =", Result = 1002m, TimestampUtc = TestTimestamps.Fixed },
            new() { Id = "2", Expression = "5 − 10 =", Result = -5m, TimestampUtc = TestTimestamps.Fixed.AddSeconds(1) },
            new() { Id = "3", Expression = "He said \"5\" + 1 =\nnext", Result = 6m, TimestampUtc = TestTimestamps.Fixed.AddSeconds(2) }
        };

        string csv = HistoryCsvExporter.BuildCsv(entries, new CalculatorDisplayOptions { Precision = 2, UseThousandsSeparator = true });
        string[] lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal("Timestamp (UTC),Expression,Result", lines[0]);
        Assert.Equal("2026-12-29T12:34:56.0000000+00:00,\"1,000 + 2 =\",1002", lines[1]);
        Assert.StartsWith("2026-12-29T12:34:57.0000000+00:00,5 − 10 =,-5", lines[2]);
        Assert.Contains("\"He said \"\"5\"\" + 1 =\nnext\",6", csv);
        Assert.EndsWith("\r\n", csv);
    }

    [Fact]
    public void BuildCsv_EmptyHistory_ContainsHeaderOnly()
    {
        var service = new HistoryService();
        Assert.Equal("Timestamp (UTC),Expression,Result\r\n", service.BuildCsv());
    }

    [Fact]
    public void BuildCsv_UsesDisplayPrecisionForResults()
    {
        HistoryEntry entry = Entry("1 ÷ 3 =", 1m / 3m);
        string csv = HistoryCsvExporter.BuildCsv([entry], new CalculatorDisplayOptions { Precision = 4 });
        Assert.Contains(",0.3333\r\n", csv);
    }

    [Fact]
    public void ExportCsv_WritesUtf8BomFileWithCurrentEntries()
    {
        using var temp = new TempDirectory();
        var service = new HistoryService(temp.Path);
        service.Add(Entry("1,000 + 2 =", 1002m), 100);
        service.Add(Entry("5 − 10 =", -5m, 1), 100);
        string exportPath = Path.Combine(temp.Path, "exports", "numera-history.csv");

        StorageResult result = service.ExportCsv(exportPath, new CalculatorDisplayOptions { Precision = 10 });

        Assert.True(result.Success, result.Message);
        byte[] bytes = File.ReadAllBytes(exportPath);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);
        string text = Encoding.UTF8.GetString(bytes[3..]);
        Assert.Equal(service.BuildCsv(new CalculatorDisplayOptions { Precision = 10 }), text);
        Assert.Contains("\"1,000 + 2 =\"", text);
        Assert.Contains(",-5\r\n", text);
    }

    [Fact]
    public void ExportCsv_InvalidPaths_FailGracefully()
    {
        using var temp = new TempDirectory();
        var service = new HistoryService(temp.Path);
        service.Add(Entry("1 + 1 =", 2m), 100);

        Assert.False(service.ExportCsv("", null).Success);
        Assert.False(service.ExportCsv("   ", null).Success);
        Assert.False(service.ExportCsv(temp.Path, null).Success); // target is a directory
        Assert.False(service.ExportCsv(Path.Combine(temp.Path, "bad\0name.csv"), null).Success);
    }

    [Fact]
    public void Add_WhenDiskIsBlocked_FailsGracefullyButKeepsSessionEntry()
    {
        using var temp = new TempDirectory();
        string blocker = Path.Combine(temp.Path, "blocker");
        File.WriteAllText(blocker, "x");
        var service = new HistoryService(Path.Combine(blocker, "nested"));

        StorageResult result = service.Add(Entry("2 + 3 =", 5m), 100);

        Assert.False(result.Success);
        Assert.Single(service.Entries);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));
    }

    [Fact]
    public void ApplyLimit_NoChange_DoesNotFailAndLowerTrimPersists()
    {
        using var temp = new TempDirectory();
        var service = new HistoryService(temp.Path);
        service.Add(Entry("1 + 1 =", 2m), 100);

        Assert.True(service.ApplyLimit(100).Success);
        service.Add(Entry("2 + 2 =", 4m, 1), 100);
        Assert.True(service.ApplyLimit(25).Success);
        Assert.Equal(2, service.Entries.Count);

        var reloaded = new HistoryService(temp.Path);
        reloaded.Load(25);
        Assert.Equal(2, reloaded.Entries.Count);
    }
}
