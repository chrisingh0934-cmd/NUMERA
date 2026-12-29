using System.Text.Json;
using Numera.Core.Calculations;
using Numera.Core.Models;
using Numera.Core.Storage;

namespace Numera.Core.Services;

/// <summary>
/// Owns the ordered calculation history (newest first) and persists it to history.json when enabled.
/// Malformed individual records are skipped; a malformed file is quarantined and the history starts empty.
/// </summary>
public sealed class HistoryService
{
    private readonly string _directory;
    private readonly List<HistoryEntry> _entries = new();

    public HistoryService(string? directory = null, bool persistenceEnabled = true)
    {
        _directory = string.IsNullOrWhiteSpace(directory) ? AppPaths.DataDirectory : directory;
        PersistenceEnabled = persistenceEnabled;
    }

    public string HistoryFilePath => Path.Combine(_directory, "history.json");

    public bool PersistenceEnabled { get; private set; }

    public IReadOnlyList<HistoryEntry> Entries => _entries;

    public StorageResult Load(int maxEntries)
    {
        _entries.Clear();
        int limit = HistoryLimits.Normalize(maxEntries);

        if (!PersistenceEnabled)
        {
            return JsonFileHelper.TryDeleteFile(HistoryFilePath, out _)
                ? StorageResult.Ok()
                : StorageResult.Fail("Saved history could not be removed.");
        }

        if (!JsonFileHelper.TryReadText(HistoryFilePath, out string? text))
        {
            return StorageResult.Fail("Saved history could not be read.");
        }

        if (text is null)
        {
            return StorageResult.Ok();
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(text, new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip
            });

            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                throw new JsonException("History root must be an array.");
            }

            foreach (JsonElement element in document.RootElement.EnumerateArray())
            {
                if (element.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                try
                {
                    HistoryEntry? entry = element.Deserialize<HistoryEntry>(JsonFileHelper.Options);
                    if (entry is not null && entry.IsValid())
                    {
                        _entries.Add(entry);
                    }
                }
                catch (JsonException)
                {
                    // Skip only the malformed record and keep the remaining valid records.
                }
                catch (NotSupportedException)
                {
                    // Skip only the malformed record.
                }
            }

            TrimToLimit(limit);
            return StorageResult.Ok();
        }
        catch (JsonException)
        {
            _entries.Clear();
            JsonFileHelper.TryQuarantine(HistoryFilePath);
            return StorageResult.Fail("Saved history was corrupted and could not be loaded.");
        }
    }

    public StorageResult Add(HistoryEntry entry, int maxEntries)
    {
        if (entry is null || !entry.IsValid())
        {
            return StorageResult.Fail("The history entry is not valid.");
        }

        if (_entries.Any(existing => string.Equals(existing.Id, entry.Id, StringComparison.Ordinal)))
        {
            return StorageResult.Fail("The history entry already exists.");
        }

        _entries.Insert(0, entry.Clone());
        TrimToLimit(HistoryLimits.Normalize(maxEntries));
        return PersistIfEnabled();
    }

    public StorageResult Delete(string id)
    {
        int index = _entries.FindIndex(entry => string.Equals(entry.Id, id, StringComparison.Ordinal));
        if (index < 0)
        {
            return StorageResult.Fail("The history entry was not found.");
        }

        _entries.RemoveAt(index);
        return PersistIfEnabled();
    }

    public StorageResult Clear()
    {
        _entries.Clear();
        return JsonFileHelper.TryDeleteFile(HistoryFilePath, out string? error)
            ? StorageResult.Ok()
            : StorageResult.Fail("History was cleared for this session, but the saved file could not be removed. " + error);
    }

    public StorageResult ApplyLimit(int maxEntries)
    {
        int limit = HistoryLimits.Normalize(maxEntries);
        int before = _entries.Count;
        TrimToLimit(limit);
        return _entries.Count == before ? StorageResult.Ok() : PersistIfEnabled();
    }

    public StorageResult SetPersistenceEnabled(bool enabled)
    {
        PersistenceEnabled = enabled;
        if (!enabled)
        {
            return JsonFileHelper.TryDeleteFile(HistoryFilePath, out string? error)
                ? StorageResult.Ok()
                : StorageResult.Fail("Saved history could not be removed. " + error);
        }

        if (_entries.Count == 0)
        {
            return JsonFileHelper.TryDeleteFile(HistoryFilePath, out string? updateError)
                ? StorageResult.Ok()
                : StorageResult.Fail("Saved history could not be updated. " + updateError);
        }

        return PersistIfEnabled();
    }

    public string BuildCsv(CalculatorDisplayOptions? options = null)
    {
        return HistoryCsvExporter.BuildCsv(_entries, options);
    }

    public StorageResult ExportCsv(string path, CalculatorDisplayOptions? options = null)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return StorageResult.Fail("Choose a valid file name for the export.");
        }

        string csv = BuildCsv(options);
        return JsonFileHelper.TryWriteTextAtomic(path, csv, out string? error, JsonFileHelper.Utf8WithBom)
            ? StorageResult.Ok()
            : StorageResult.Fail("History could not be exported. " + error);
    }

    private void TrimToLimit(int limit)
    {
        if (_entries.Count > limit)
        {
            _entries.RemoveRange(limit, _entries.Count - limit);
        }
    }

    private StorageResult PersistIfEnabled()
    {
        if (!PersistenceEnabled)
        {
            return StorageResult.Ok();
        }

        if (_entries.Count == 0)
        {
            return JsonFileHelper.TryDeleteFile(HistoryFilePath, out string? deleteError)
                ? StorageResult.Ok()
                : StorageResult.Fail("Saved history could not be updated. " + deleteError);
        }

        string json = JsonSerializer.Serialize(_entries, JsonFileHelper.Options);
        return JsonFileHelper.TryWriteTextAtomic(HistoryFilePath, json, out string? error)
            ? StorageResult.Ok()
            : StorageResult.Fail("The calculation was kept for this session, but history could not be saved. " + error);
    }
}
