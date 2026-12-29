using System.Globalization;
using System.Security;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Numera.Core.Storage;

/// <summary>Shared, defensive file helpers for JSON state files and exports.</summary>
public static class JsonFileHelper
{
    public static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    public static readonly UTF8Encoding Utf8WithBom = new(encoderShouldEmitUTF8Identifier: true);

    public static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    /// <summary>Reads UTF-8 text. A missing file returns true with <paramref name="text"/> set to null.</summary>
    public static bool TryReadText(string path, out string? text)
    {
        text = null;
        try
        {
            if (!File.Exists(path))
            {
                return true;
            }

            text = File.ReadAllText(path, Encoding.UTF8);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (NotSupportedException)
        {
            return false;
        }
        catch (SecurityException)
        {
            return false;
        }
    }

    /// <summary>Writes text through a temporary file in the same directory, then replaces the target.</summary>
    public static bool TryWriteTextAtomic(string path, string content, out string? error, Encoding? encoding = null)
    {
        error = null;
        string? temporaryPath = null;

        try
        {
            string? directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(temporaryPath, content, encoding ?? Utf8NoBom);
            File.Move(temporaryPath, path, overwrite: true);
            temporaryPath = null;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or SecurityException)
        {
            error = ex is UnauthorizedAccessException
                ? "The folder or file is not accessible."
                : "The file could not be written.";
            return false;
        }
        finally
        {
            if (temporaryPath is not null)
            {
                try
                {
                    if (File.Exists(temporaryPath))
                    {
                        File.Delete(temporaryPath);
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or SecurityException)
                {
                    // Best-effort cleanup only.
                }
            }
        }
    }

    public static bool TryDeleteFile(string path, out string? error)
    {
        error = null;
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or SecurityException)
        {
            error = ex is UnauthorizedAccessException
                ? "The file is not accessible."
                : "The file could not be removed.";
            return false;
        }
    }

    /// <summary>Renames a malformed file to a timestamped ".corrupt-*" name so it is preserved for inspection.</summary>
    public static bool TryQuarantine(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return false;
            }

            string timestamp = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
            string quarantinePath = path + ".corrupt-" + timestamp;
            if (File.Exists(quarantinePath))
            {
                quarantinePath += "-" + Guid.NewGuid().ToString("N")[..8];
            }

            File.Move(path, quarantinePath);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or SecurityException)
        {
            return false;
        }
    }
}
