using System.Text.Json;
using Numera.Core.Models;
using Numera.Core.Storage;

namespace Numera.Core.Services;

/// <summary>Loads and saves validated user preferences as JSON with corruption recovery.</summary>
public sealed class SettingsService
{
    private readonly string _directory;

    public SettingsService(string? directory = null)
    {
        _directory = string.IsNullOrWhiteSpace(directory) ? AppPaths.DataDirectory : directory;
    }

    public string SettingsFilePath => Path.Combine(_directory, "settings.json");

    public AppSettings Load()
    {
        if (!JsonFileHelper.TryReadText(SettingsFilePath, out string? text))
        {
            return AppSettings.CreateDefault();
        }

        if (text is null)
        {
            return AppSettings.CreateDefault();
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            JsonFileHelper.TryQuarantine(SettingsFilePath);
            return AppSettings.CreateDefault();
        }

        try
        {
            AppSettings? loaded = JsonSerializer.Deserialize<AppSettings>(text, JsonFileHelper.Options);
            if (loaded is null)
            {
                JsonFileHelper.TryQuarantine(SettingsFilePath);
                return AppSettings.CreateDefault();
            }

            return loaded.Normalize();
        }
        catch (JsonException)
        {
            JsonFileHelper.TryQuarantine(SettingsFilePath);
            return AppSettings.CreateDefault();
        }
        catch (NotSupportedException)
        {
            JsonFileHelper.TryQuarantine(SettingsFilePath);
            return AppSettings.CreateDefault();
        }
    }

    public StorageResult Save(AppSettings settings)
    {
        AppSettings normalized = (settings ?? AppSettings.CreateDefault()).Normalize();
        string json = JsonSerializer.Serialize(normalized, JsonFileHelper.Options);
        return JsonFileHelper.TryWriteTextAtomic(SettingsFilePath, json, out string? error)
            ? StorageResult.Ok()
            : StorageResult.Fail("Settings could not be saved. " + error);
    }

    public StorageResult Reset()
    {
        return JsonFileHelper.TryDeleteFile(SettingsFilePath, out string? error)
            ? StorageResult.Ok()
            : StorageResult.Fail("Settings could not be reset. " + error);
    }
}
