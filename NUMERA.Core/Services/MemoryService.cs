using System.Text.Json;
using Numera.Core.Models;
using Numera.Core.Storage;

namespace Numera.Core.Services;

/// <summary>Persists the memory register to memory.json with graceful recovery from unreadable or malformed files.</summary>
public sealed class MemoryService
{
    private readonly string _directory;

    public MemoryService(string? directory = null)
    {
        _directory = string.IsNullOrWhiteSpace(directory) ? AppPaths.DataDirectory : directory;
    }

    public string MemoryFilePath => Path.Combine(_directory, "memory.json");

    public MemoryState Load()
    {
        if (!JsonFileHelper.TryReadText(MemoryFilePath, out string? text) || text is null)
        {
            return MemoryState.Empty();
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            JsonFileHelper.TryQuarantine(MemoryFilePath);
            return MemoryState.Empty();
        }

        try
        {
            MemoryState? state = JsonSerializer.Deserialize<MemoryState>(text, JsonFileHelper.Options);
            if (state is null)
            {
                JsonFileHelper.TryQuarantine(MemoryFilePath);
                return MemoryState.Empty();
            }

            return state.HasValue
                ? new MemoryState { HasValue = true, Value = state.Value == 0m ? 0m : state.Value }
                : MemoryState.Empty();
        }
        catch (JsonException)
        {
            JsonFileHelper.TryQuarantine(MemoryFilePath);
            return MemoryState.Empty();
        }
        catch (NotSupportedException)
        {
            JsonFileHelper.TryQuarantine(MemoryFilePath);
            return MemoryState.Empty();
        }
    }

    public StorageResult Save(MemoryState state)
    {
        if (state is null)
        {
            return StorageResult.Fail("Memory state is not valid.");
        }

        if (!state.HasValue)
        {
            return Clear();
        }

        MemoryState normalized = new()
        {
            HasValue = true,
            Value = state.Value == 0m ? 0m : state.Value
        };
        string json = JsonSerializer.Serialize(normalized, JsonFileHelper.Options);
        return JsonFileHelper.TryWriteTextAtomic(MemoryFilePath, json, out string? error)
            ? StorageResult.Ok()
            : StorageResult.Fail("Memory could not be saved. " + error);
    }

    public StorageResult Clear()
    {
        return JsonFileHelper.TryDeleteFile(MemoryFilePath, out string? error)
            ? StorageResult.Ok()
            : StorageResult.Fail("Saved memory could not be removed. " + error);
    }
}
