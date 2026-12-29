using Numera.Core.Models;
using Numera.Core.Services;

namespace Numera.Desktop.ViewModels;

public enum SettingsChange
{
    Theme,
    AlwaysOnTop,
    Display,
    HistoryLimit,
    SaveHistory,
    SaveMemory,
    Reset
}

public sealed class SettingsChangedEventArgs : EventArgs
{
    public SettingsChangedEventArgs(SettingsChange change, AppSettings settings)
    {
        Change = change;
        Settings = settings;
    }

    public SettingsChange Change { get; }

    public AppSettings Settings { get; }
}

public sealed record OptionItem<T>(T Value, string Label);

/// <summary>Two-way settings panel model. Every valid change is validated, saved immediately and announced.</summary>
public sealed class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _service;
    private AppSettings _settings;

    public SettingsViewModel(SettingsService service, AppSettings settings)
    {
        _service = service;
        _settings = (settings ?? AppSettings.CreateDefault()).Normalize();

        PrecisionOptions = DisplayPrecision.Values
            .Select(value => new OptionItem<int>(value, value == 1 ? "1 decimal" : value + " decimals"))
            .ToArray();
        HistoryLimitOptions = HistoryLimits.Values
            .Select(value => new OptionItem<int>(value, value + " entries"))
            .ToArray();
    }

    public event EventHandler<SettingsChangedEventArgs>? Changed;

    public event EventHandler<string>? PersistenceFailed;

    public IReadOnlyList<OptionItem<int>> PrecisionOptions { get; }

    public IReadOnlyList<OptionItem<int>> HistoryLimitOptions { get; }

    public AppSettings Current => _settings.Clone();

    public ThemeMode Theme
    {
        get => _settings.Theme;
        set
        {
            if (_settings.Theme == value)
            {
                return;
            }

            _settings.Theme = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsSystemTheme));
            OnPropertyChanged(nameof(IsDarkTheme));
            OnPropertyChanged(nameof(IsLightTheme));
            Commit(SettingsChange.Theme);
        }
    }

    public bool IsSystemTheme
    {
        get => Theme == ThemeMode.System;
        set
        {
            if (value)
            {
                Theme = ThemeMode.System;
            }
        }
    }

    public bool IsDarkTheme
    {
        get => Theme == ThemeMode.Dark;
        set
        {
            if (value)
            {
                Theme = ThemeMode.Dark;
            }
        }
    }

    public bool IsLightTheme
    {
        get => Theme == ThemeMode.Light;
        set
        {
            if (value)
            {
                Theme = ThemeMode.Light;
            }
        }
    }

    public bool AlwaysOnTop
    {
        get => _settings.AlwaysOnTop;
        set
        {
            if (_settings.AlwaysOnTop == value)
            {
                return;
            }

            _settings.AlwaysOnTop = value;
            OnPropertyChanged();
            Commit(SettingsChange.AlwaysOnTop);
        }
    }

    public bool UseThousandsSeparator
    {
        get => _settings.UseThousandsSeparator;
        set
        {
            if (_settings.UseThousandsSeparator == value)
            {
                return;
            }

            _settings.UseThousandsSeparator = value;
            OnPropertyChanged();
            Commit(SettingsChange.Display);
        }
    }

    public int SelectedPrecision
    {
        get => _settings.DisplayPrecision;
        set
        {
            int normalized = DisplayPrecision.Normalize(value);
            if (_settings.DisplayPrecision == normalized)
            {
                return;
            }

            _settings.DisplayPrecision = normalized;
            OnPropertyChanged();
            Commit(SettingsChange.Display);
        }
    }

    public bool SaveCalculationHistory
    {
        get => _settings.SaveCalculationHistory;
        set
        {
            if (_settings.SaveCalculationHistory == value)
            {
                return;
            }

            _settings.SaveCalculationHistory = value;
            OnPropertyChanged();
            Commit(SettingsChange.SaveHistory);
        }
    }

    public bool SaveMemoryBetweenSessions
    {
        get => _settings.SaveMemoryBetweenSessions;
        set
        {
            if (_settings.SaveMemoryBetweenSessions == value)
            {
                return;
            }

            _settings.SaveMemoryBetweenSessions = value;
            OnPropertyChanged();
            Commit(SettingsChange.SaveMemory);
        }
    }

    public int SelectedHistoryLimit
    {
        get => _settings.HistoryLimit;
        set
        {
            int normalized = HistoryLimits.Normalize(value);
            if (_settings.HistoryLimit == normalized)
            {
                return;
            }

            _settings.HistoryLimit = normalized;
            OnPropertyChanged();
            Commit(SettingsChange.HistoryLimit);
        }
    }

    public void ResetToDefaults()
    {
        _settings.CopyFrom(AppSettings.CreateDefault());
        RaiseAllProperties();

        StorageResult result = _service.Save(_settings);
        if (!result.Success)
        {
            PersistenceFailed?.Invoke(this, result.Message ?? "Settings could not be saved.");
        }

        Changed?.Invoke(this, new SettingsChangedEventArgs(SettingsChange.Reset, Current));
    }

    private void Commit(SettingsChange change)
    {
        StorageResult result = _service.Save(_settings);
        if (!result.Success)
        {
            PersistenceFailed?.Invoke(this, result.Message ?? "Settings could not be saved.");
        }

        Changed?.Invoke(this, new SettingsChangedEventArgs(change, Current));
    }

    private void RaiseAllProperties()
    {
        OnPropertyChanged(nameof(Theme));
        OnPropertyChanged(nameof(IsSystemTheme));
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(IsLightTheme));
        OnPropertyChanged(nameof(AlwaysOnTop));
        OnPropertyChanged(nameof(UseThousandsSeparator));
        OnPropertyChanged(nameof(SelectedPrecision));
        OnPropertyChanged(nameof(SaveCalculationHistory));
        OnPropertyChanged(nameof(SaveMemoryBetweenSessions));
        OnPropertyChanged(nameof(SelectedHistoryLimit));
    }
}
