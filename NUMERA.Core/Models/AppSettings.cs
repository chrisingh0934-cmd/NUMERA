namespace Numera.Core.Models;

public enum ThemeMode
{
    System,
    Dark,
    Light
}

/// <summary>Window size limits and defaults in device-independent pixels (logical pixels).</summary>
public static class WindowMetrics
{
    public const double DefaultWidth = 404;
    public const double DefaultHeight = 620;
    public const double MinWidth = 344;
    public const double MinHeight = 548;
    public const double MaxReasonableSize = 10000;
}

public sealed class WindowPlacementSettings
{
    public bool HasSavedPlacement { get; set; }

    public double Left { get; set; }

    public double Top { get; set; }

    public double Width { get; set; } = WindowMetrics.DefaultWidth;

    public double Height { get; set; } = WindowMetrics.DefaultHeight;

    public bool IsMaximized { get; set; }

    public WindowPlacementSettings Clone()
    {
        return new WindowPlacementSettings
        {
            HasSavedPlacement = HasSavedPlacement,
            Left = Left,
            Top = Top,
            Width = Width,
            Height = Height,
            IsMaximized = IsMaximized
        };
    }

    public WindowPlacementSettings Normalize()
    {
        double width = double.IsFinite(Width) && Width > 0
            ? Math.Clamp(Width, WindowMetrics.MinWidth, WindowMetrics.MaxReasonableSize)
            : WindowMetrics.DefaultWidth;
        double height = double.IsFinite(Height) && Height > 0
            ? Math.Clamp(Height, WindowMetrics.MinHeight, WindowMetrics.MaxReasonableSize)
            : WindowMetrics.DefaultHeight;
        bool validPosition = HasSavedPlacement && double.IsFinite(Left) && double.IsFinite(Top);

        return new WindowPlacementSettings
        {
            HasSavedPlacement = validPosition,
            Left = validPosition ? Left : 0,
            Top = validPosition ? Top : 0,
            Width = width,
            Height = height,
            IsMaximized = validPosition && IsMaximized
        };
    }
}

/// <summary>All user preferences persisted in %LOCALAPPDATA%\NUMERA\settings.json.</summary>
public sealed class AppSettings
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    public ThemeMode Theme { get; set; } = ThemeMode.System;

    public bool AlwaysOnTop { get; set; }

    public bool UseThousandsSeparator { get; set; } = true;

    public int DisplayPrecision { get; set; } = Numera.Core.Models.DisplayPrecision.Default;

    public bool SaveCalculationHistory { get; set; } = true;

    public bool SaveMemoryBetweenSessions { get; set; } = true;

    public int HistoryLimit { get; set; } = HistoryLimits.Default;

    public WindowPlacementSettings Window { get; set; } = new();

    public static AppSettings CreateDefault()
    {
        return new AppSettings().Normalize();
    }

    /// <summary>Returns a validated copy. Invalid enum values and finite-number violations are replaced by defaults.</summary>
    public AppSettings Normalize()
    {
        return new AppSettings
        {
            SchemaVersion = CurrentSchemaVersion,
            Theme = Enum.IsDefined(Theme) ? Theme : ThemeMode.System,
            AlwaysOnTop = AlwaysOnTop,
            UseThousandsSeparator = UseThousandsSeparator,
            DisplayPrecision = Numera.Core.Models.DisplayPrecision.Normalize(DisplayPrecision),
            SaveCalculationHistory = SaveCalculationHistory,
            SaveMemoryBetweenSessions = SaveMemoryBetweenSessions,
            HistoryLimit = HistoryLimits.Normalize(HistoryLimit),
            Window = (Window ?? new WindowPlacementSettings()).Normalize()
        };
    }

    public AppSettings Clone()
    {
        return new AppSettings
        {
            SchemaVersion = SchemaVersion,
            Theme = Theme,
            AlwaysOnTop = AlwaysOnTop,
            UseThousandsSeparator = UseThousandsSeparator,
            DisplayPrecision = DisplayPrecision,
            SaveCalculationHistory = SaveCalculationHistory,
            SaveMemoryBetweenSessions = SaveMemoryBetweenSessions,
            HistoryLimit = HistoryLimit,
            Window = (Window ?? new WindowPlacementSettings()).Clone()
        };
    }

    /// <summary>Replaces every preference in this instance with the normalized values from <paramref name="other"/>.</summary>
    public void CopyFrom(AppSettings other)
    {
        AppSettings normalized = (other ?? CreateDefault()).Normalize();
        SchemaVersion = normalized.SchemaVersion;
        Theme = normalized.Theme;
        AlwaysOnTop = normalized.AlwaysOnTop;
        UseThousandsSeparator = normalized.UseThousandsSeparator;
        DisplayPrecision = normalized.DisplayPrecision;
        SaveCalculationHistory = normalized.SaveCalculationHistory;
        SaveMemoryBetweenSessions = normalized.SaveMemoryBetweenSessions;
        HistoryLimit = normalized.HistoryLimit;
        Window = normalized.Window.Clone();
    }
}

public sealed record StorageResult(bool Success, string? Message = null)
{
    public static StorageResult Ok()
    {
        return new StorageResult(true);
    }

    public static StorageResult Fail(string message)
    {
        return new StorageResult(false, message);
    }
}
