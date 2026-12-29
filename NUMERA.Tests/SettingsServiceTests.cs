using System.Text.Json;
using Numera.Core.Models;
using Numera.Core.Services;

namespace Numera.Tests;

public class SettingsServiceTests
{
    [Fact]
    public void Load_MissingFile_ReturnsSensibleDefaults()
    {
        using var temp = new TempDirectory();
        var service = new SettingsService(temp.Path);

        AppSettings settings = service.Load();

        Assert.Equal(AppSettings.CurrentSchemaVersion, settings.SchemaVersion);
        Assert.Equal(ThemeMode.System, settings.Theme);
        Assert.False(settings.AlwaysOnTop);
        Assert.True(settings.UseThousandsSeparator);
        Assert.Equal(DisplayPrecision.Default, settings.DisplayPrecision);
        Assert.True(settings.SaveCalculationHistory);
        Assert.True(settings.SaveMemoryBetweenSessions);
        Assert.Equal(HistoryLimits.Default, settings.HistoryLimit);
        Assert.False(settings.Window.HasSavedPlacement);
        Assert.Equal(WindowMetrics.DefaultWidth, settings.Window.Width);
        Assert.Equal(WindowMetrics.DefaultHeight, settings.Window.Height);
        Assert.False(settings.Window.IsMaximized);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsEveryPreference()
    {
        using var temp = new TempDirectory();
        var service = new SettingsService(temp.Path);
        var original = new AppSettings
        {
            Theme = ThemeMode.Dark,
            AlwaysOnTop = true,
            UseThousandsSeparator = false,
            DisplayPrecision = 12,
            SaveCalculationHistory = false,
            SaveMemoryBetweenSessions = false,
            HistoryLimit = 250,
            Window = new WindowPlacementSettings
            {
                HasSavedPlacement = true,
                Left = 120.5,
                Top = 80.25,
                Width = 510,
                Height = 720,
                IsMaximized = true
            }
        };

        StorageResult save = service.Save(original);
        Assert.True(save.Success, save.Message);

        AppSettings loaded = new SettingsService(temp.Path).Load();
        Assert.Equal(ThemeMode.Dark, loaded.Theme);
        Assert.True(loaded.AlwaysOnTop);
        Assert.False(loaded.UseThousandsSeparator);
        Assert.Equal(12, loaded.DisplayPrecision);
        Assert.False(loaded.SaveCalculationHistory);
        Assert.False(loaded.SaveMemoryBetweenSessions);
        Assert.Equal(250, loaded.HistoryLimit);
        Assert.True(loaded.Window.HasSavedPlacement);
        Assert.Equal(120.5, loaded.Window.Left);
        Assert.Equal(80.25, loaded.Window.Top);
        Assert.Equal(510, loaded.Window.Width);
        Assert.Equal(720, loaded.Window.Height);
        Assert.True(loaded.Window.IsMaximized);
    }

    [Fact]
    public void Save_WritesCamelCaseJsonWithStringTheme()
    {
        using var temp = new TempDirectory();
        var service = new SettingsService(temp.Path);
        service.Save(new AppSettings { Theme = ThemeMode.Light });

        string json = File.ReadAllText(service.SettingsFilePath);
        Assert.Contains("\"theme\": \"Light\"", json);
        Assert.Contains("\"displayPrecision\": 10", json);
        Assert.Contains("\"saveCalculationHistory\": true", json);
        Assert.DoesNotContain(temp.Path + ".tmp", Directory.GetFiles(temp.Path).Single());
    }

    [Theory]
    [InlineData(99, 12)]
    [InlineData(0, 2)]
    [InlineData(7, 6)]
    public void Save_NormalizesUnsupportedPrecision(int input, int expected)
    {
        using var temp = new TempDirectory();
        var service = new SettingsService(temp.Path);
        Assert.True(service.Save(new AppSettings { DisplayPrecision = input }).Success);
        Assert.Equal(expected, service.Load().DisplayPrecision);
    }

    [Theory]
    [InlineData(-20, 25)]
    [InlineData(2, 25)]
    [InlineData(111, 100)]
    [InlineData(9000, 500)]
    public void Save_NormalizesUnsupportedHistoryLimit(int input, int expected)
    {
        using var temp = new TempDirectory();
        var service = new SettingsService(temp.Path);
        Assert.True(service.Save(new AppSettings { HistoryLimit = input }).Success);
        Assert.Equal(expected, service.Load().HistoryLimit);
    }

    [Fact]
    public void Load_CorruptJson_QuarantinesFileAndReturnsDefaults()
    {
        using var temp = new TempDirectory();
        var service = new SettingsService(temp.Path);
        File.WriteAllText(service.SettingsFilePath, "{ this is not valid json");

        AppSettings loaded = service.Load();

        Assert.Equal(ThemeMode.System, loaded.Theme);
        Assert.Equal(DisplayPrecision.Default, loaded.DisplayPrecision);
        Assert.False(File.Exists(service.SettingsFilePath));
        Assert.Single(Directory.GetFiles(temp.Path, "settings.json.corrupt-*"));
    }

    [Fact]
    public void Load_EmptyFile_QuarantinesAndReturnsDefaults()
    {
        using var temp = new TempDirectory();
        var service = new SettingsService(temp.Path);
        File.WriteAllText(service.SettingsFilePath, "   ");

        AppSettings loaded = service.Load();

        Assert.Equal(ThemeMode.System, loaded.Theme);
        Assert.Single(Directory.GetFiles(temp.Path, "settings.json.corrupt-*"));
    }

    [Fact]
    public void Load_InvalidEnumString_RecoversWithDefaults()
    {
        using var temp = new TempDirectory();
        var service = new SettingsService(temp.Path);
        File.WriteAllText(service.SettingsFilePath, "{ \"theme\": \"Neon\" }");

        AppSettings loaded = service.Load();

        Assert.Equal(ThemeMode.System, loaded.Theme);
        Assert.Single(Directory.GetFiles(temp.Path, "settings.json.corrupt-*"));
    }

    [Fact]
    public void Load_PartialJson_UsesDefaultsForMissingProperties()
    {
        using var temp = new TempDirectory();
        var service = new SettingsService(temp.Path);
        File.WriteAllText(service.SettingsFilePath, "{ \"theme\": \"Dark\", \"alwaysOnTop\": true, \"unknownFutureSetting\": 123 }");

        AppSettings loaded = service.Load();

        Assert.Equal(ThemeMode.Dark, loaded.Theme);
        Assert.True(loaded.AlwaysOnTop);
        Assert.True(loaded.UseThousandsSeparator);
        Assert.Equal(10, loaded.DisplayPrecision);
        Assert.Equal(100, loaded.HistoryLimit);
    }

    [Fact]
    public void Load_OutOfRangeAndFractionalJsonValues_AreNormalized()
    {
        using var temp = new TempDirectory();
        var service = new SettingsService(temp.Path);
        File.WriteAllText(service.SettingsFilePath, """
        {
          "theme": "Light",
          "displayPrecision": 7,
          "historyLimit": 111,
          "window": { "hasSavedPlacement": true, "left": 10, "top": 20, "width": -5, "height": 0, "isMaximized": true }
        }
        """);

        AppSettings loaded = service.Load();

        Assert.Equal(ThemeMode.Light, loaded.Theme);
        Assert.Equal(6, loaded.DisplayPrecision);
        Assert.Equal(100, loaded.HistoryLimit);
        Assert.True(loaded.Window.HasSavedPlacement);
        Assert.Equal(10, loaded.Window.Left);
        Assert.Equal(20, loaded.Window.Top);
        Assert.Equal(WindowMetrics.DefaultWidth, loaded.Window.Width);
        Assert.Equal(WindowMetrics.DefaultHeight, loaded.Window.Height);
        Assert.True(loaded.Window.IsMaximized);
    }

    [Fact]
    public void Normalize_RejectsNonFiniteAndInvalidWindowValues()
    {
        var settings = new AppSettings
        {
            Window = new WindowPlacementSettings
            {
                HasSavedPlacement = true,
                Left = double.NaN,
                Top = double.PositiveInfinity,
                Width = double.NaN,
                Height = -50,
                IsMaximized = true
            }
        };

        AppSettings normalized = settings.Normalize();

        Assert.False(normalized.Window.HasSavedPlacement);
        Assert.Equal(0, normalized.Window.Left);
        Assert.Equal(0, normalized.Window.Top);
        Assert.Equal(WindowMetrics.DefaultWidth, normalized.Window.Width);
        Assert.Equal(WindowMetrics.DefaultHeight, normalized.Window.Height);
        Assert.False(normalized.Window.IsMaximized);
    }

    [Fact]
    public void Normalize_ClampsExtremeWindowSizes()
    {
        var settings = new AppSettings
        {
            Window = new WindowPlacementSettings
            {
                HasSavedPlacement = true,
                Left = 10,
                Top = 10,
                Width = 999999,
                Height = 5,
                IsMaximized = false
            }
        };

        AppSettings normalized = settings.Normalize();

        Assert.Equal(WindowMetrics.MaxReasonableSize, normalized.Window.Width);
        Assert.Equal(WindowMetrics.MinHeight, normalized.Window.Height);
    }

    [Fact]
    public void Normalize_InvalidEnum_BecomesSystem()
    {
        var settings = new AppSettings { Theme = (ThemeMode)999 };
        Assert.Equal(ThemeMode.System, settings.Normalize().Theme);
    }

    [Fact]
    public void Save_InaccessibleDirectory_FailsGracefully()
    {
        using var temp = new TempDirectory();
        string blocker = Path.Combine(temp.Path, "not-a-directory");
        File.WriteAllText(blocker, "block");
        var service = new SettingsService(Path.Combine(blocker, "child"));

        StorageResult result = service.Save(new AppSettings());

        Assert.False(result.Success);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));

        AppSettings loaded = service.Load();
        Assert.Equal(ThemeMode.System, loaded.Theme);
    }

    [Fact]
    public void Reset_DeletesFileAndMissingFileIsOk()
    {
        using var temp = new TempDirectory();
        var service = new SettingsService(temp.Path);
        service.Save(new AppSettings { Theme = ThemeMode.Dark });
        Assert.True(File.Exists(service.SettingsFilePath));

        Assert.True(service.Reset().Success);
        Assert.False(File.Exists(service.SettingsFilePath));
        Assert.Equal(ThemeMode.System, service.Load().Theme);
        Assert.True(service.Reset().Success);
    }

    [Fact]
    public void Save_DoesNotLeaveTemporaryFiles()
    {
        using var temp = new TempDirectory();
        var service = new SettingsService(temp.Path);
        service.Save(new AppSettings());
        service.Save(new AppSettings { Theme = ThemeMode.Dark });

        Assert.Empty(Directory.GetFiles(temp.Path, "*.tmp"));
        Assert.Single(Directory.GetFiles(temp.Path));
    }

    [Fact]
    public void CopyFrom_ReplacesAllValuesWithNormalizedCopy()
    {
        var target = new AppSettings { Theme = ThemeMode.Dark, DisplayPrecision = 12 };
        var source = new AppSettings { Theme = ThemeMode.Light, DisplayPrecision = 99, HistoryLimit = -1 };

        target.CopyFrom(source);

        Assert.Equal(ThemeMode.Light, target.Theme);
        Assert.Equal(12, target.DisplayPrecision);
        Assert.Equal(25, target.HistoryLimit);
        Assert.NotSame(source.Window, target.Window);
    }

    [Fact]
    public void SerializerOptions_AreCaseInsensitiveAndAllowTrailingCommas()
    {
        using var temp = new TempDirectory();
        var service = new SettingsService(temp.Path);
        File.WriteAllText(service.SettingsFilePath, "{ \"THEME\": \"Dark\", \"DisplayPrecision\": 8, }");

        AppSettings loaded = service.Load();

        Assert.Equal(ThemeMode.Dark, loaded.Theme);
        Assert.Equal(8, loaded.DisplayPrecision);
    }
}
