using System.Windows.Input;
using Numera.Core.Calculations;
using Numera.Core.Formatting;
using Numera.Core.Models;
using Numera.Core.Services;
using Numera.Desktop.Services;

namespace Numera.Desktop.ViewModels;

public enum AppPanel
{
    None,
    History,
    Settings
}

public sealed class MainViewModel : ObservableObject
{
    private readonly CalculatorEngine _engine;
    private readonly SettingsService _settingsService;
    private readonly MemoryService _memoryService;
    private readonly ThemeManager _themeManager;
    private readonly IClipboardService _clipboard;
    private readonly IFileDialogService _fileDialogs;

    private CalculatorDisplayOptions _displayOptions;
    private Action? _pendingConfirmation;
    private CancellationTokenSource? _statusTimer;

    private string _displayText = "0";
    private string _secondaryText = string.Empty;
    private double _displayFontSize = 54;
    private bool _isError;
    private string _errorDetail = string.Empty;
    private string _displayAccessibleName = "Result 0";
    private bool _hasMemory;
    private string _memoryText = string.Empty;
    private string _memoryTooltip = string.Empty;
    private string _memoryAccessibleName = "Memory empty";

    private AppPanel _activePanel = AppPanel.None;
    private string _statusMessage = string.Empty;

    private bool _isConfirmationOpen;
    private string _confirmationTitle = string.Empty;
    private string _confirmationMessage = string.Empty;
    private string _confirmationConfirmText = "Confirm";
    private bool _confirmationDestructive;

    public MainViewModel(
        CalculatorEngine engine,
        SettingsService settingsService,
        HistoryService historyService,
        MemoryService memoryService,
        ThemeManager themeManager,
        IClipboardService clipboard,
        IFileDialogService fileDialogs,
        AppSettings initialSettings)
    {
        _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        _memoryService = memoryService ?? throw new ArgumentNullException(nameof(memoryService));
        _themeManager = themeManager ?? throw new ArgumentNullException(nameof(themeManager));
        _clipboard = clipboard ?? throw new ArgumentNullException(nameof(clipboard));
        _fileDialogs = fileDialogs ?? throw new ArgumentNullException(nameof(fileDialogs));

        AppSettings settings = (initialSettings ?? AppSettings.CreateDefault()).Normalize();
        _displayOptions = new CalculatorDisplayOptions
        {
            Precision = settings.DisplayPrecision,
            UseThousandsSeparator = settings.UseThousandsSeparator
        };
        _engine.DisplayOptions = _displayOptions;

        Settings = new SettingsViewModel(settingsService, settings);
        Settings.Changed += OnSettingsChanged;
        Settings.PersistenceFailed += (_, message) => ShowStatus(message);

        History = new HistoryPanelViewModel(historyService);
        StorageResult historyLoad = History.Initialize(settings.HistoryLimit, _displayOptions);

        if (settings.SaveMemoryBetweenSessions)
        {
            MemoryState memory = memoryService.Load();
            if (memory.HasValue)
            {
                _engine.RestoreMemory(memory.Value);
            }
        }
        else
        {
            memoryService.Clear();
        }

        _engine.CalculationCompleted += OnCalculationCompleted;
        InitializeCommands();
        RefreshFromEngine();

        if (!historyLoad.Success && !string.IsNullOrWhiteSpace(historyLoad.Message))
        {
            ShowStatus(historyLoad.Message + " History started empty.");
        }
    }

    public SettingsViewModel Settings { get; }

    public HistoryPanelViewModel History { get; }

    public bool IsPinned => Settings.AlwaysOnTop;

    public string DisplayText => _displayText;

    public string SecondaryText => _secondaryText;

    public double DisplayFontSize => _displayFontSize;

    public bool IsError => _isError;

    public string ErrorDetail => _errorDetail;

    public string DisplayAccessibleName => _displayAccessibleName;

    public bool HasMemory => _hasMemory;

    public string MemoryText => _memoryText;

    public string MemoryTooltip => _memoryTooltip;

    public string MemoryAccessibleName => _memoryAccessibleName;

    public AppPanel ActivePanel => _activePanel;

    public bool IsHistoryOpen => _activePanel == AppPanel.History;

    public bool IsSettingsOpen => _activePanel == AppPanel.Settings;

    public bool IsCalculatorEnabled => _activePanel == AppPanel.None && !_isConfirmationOpen;

    public bool IsPanelContentEnabled => !_isConfirmationOpen;

    public bool IsConfirmationClosed => !_isConfirmationOpen;

    public string StatusMessage => _statusMessage;

    public bool HasStatusMessage => !string.IsNullOrEmpty(_statusMessage);

    public bool IsConfirmationOpen => _isConfirmationOpen;

    public string ConfirmationTitle => _confirmationTitle;

    public string ConfirmationMessage => _confirmationMessage;

    public string ConfirmationConfirmText => _confirmationConfirmText;

    public bool IsConfirmationDestructive => _confirmationDestructive;

    public string VersionText => "Version 1.0.1";

    public ICommand DigitCommand { get; private set; } = null!;

    public ICommand DecimalCommand { get; private set; } = null!;

    public ICommand OperatorCommand { get; private set; } = null!;

    public ICommand UnaryCommand { get; private set; } = null!;

    public ICommand EqualsCommand { get; private set; } = null!;

    public ICommand ClearAllCommand { get; private set; } = null!;

    public ICommand ClearEntryCommand { get; private set; } = null!;

    public ICommand BackspaceCommand { get; private set; } = null!;

    public ICommand ToggleSignCommand { get; private set; } = null!;

    public ICommand PercentCommand { get; private set; } = null!;

    public ICommand MemoryCommand { get; private set; } = null!;

    public ICommand CopyResultCommand { get; private set; } = null!;

    public ICommand PasteCommand { get; private set; } = null!;

    public ICommand ToggleHistoryCommand { get; private set; } = null!;

    public ICommand ToggleSettingsCommand { get; private set; } = null!;

    public ICommand ClosePanelCommand { get; private set; } = null!;

    public ICommand UseHistoryResultCommand { get; private set; } = null!;

    public ICommand CopyHistoryResultCommand { get; private set; } = null!;

    public ICommand CopyHistoryCalculationCommand { get; private set; } = null!;

    public ICommand DeleteHistoryEntryCommand { get; private set; } = null!;

    public ICommand RequestClearHistoryCommand { get; private set; } = null!;

    public ICommand ExportHistoryCommand { get; private set; } = null!;

    public ICommand RequestResetPreferencesCommand { get; private set; } = null!;

    public ICommand ConfirmDialogCommand { get; private set; } = null!;

    public ICommand CancelDialogCommand { get; private set; } = null!;

    public void InputDigit(int digit)
    {
        _engine.InputDigit(digit);
        RefreshFromEngine();
    }

    public void InputDecimalPoint()
    {
        _engine.InputDecimalPoint();
        RefreshFromEngine();
    }

    public void ApplyOperator(BinaryOperator operation)
    {
        _engine.ApplyOperator(operation);
        RefreshFromEngine();
    }

    public void Calculate()
    {
        _engine.Equals();
        RefreshFromEngine();
    }

    public void ApplyUnary(UnaryOperation operation)
    {
        _engine.ApplyUnary(operation);
        RefreshFromEngine();
    }

    public void ApplyPercent()
    {
        _engine.ApplyPercent();
        RefreshFromEngine();
    }

    public void ToggleSign()
    {
        _engine.ToggleSign();
        RefreshFromEngine();
    }

    public void Backspace()
    {
        _engine.Backspace();
        RefreshFromEngine();
    }

    public void ClearEntry()
    {
        _engine.ClearEntry();
        RefreshFromEngine();
    }

    public void ClearAll()
    {
        _engine.ClearAll();
        RefreshFromEngine();
    }

    public void MemoryClear()
    {
        _engine.MemoryClear();
        RefreshFromEngine();
        PersistMemoryIfEnabled();
    }

    public void MemoryRecall()
    {
        _engine.MemoryRecall();
        RefreshFromEngine();
    }

    public void MemoryAdd()
    {
        _engine.MemoryAdd();
        RefreshFromEngine();
        PersistMemoryIfEnabled();
    }

    public void MemorySubtract()
    {
        _engine.MemorySubtract();
        RefreshFromEngine();
        PersistMemoryIfEnabled();
    }

    public void MemoryStore()
    {
        _engine.MemoryStore();
        RefreshFromEngine();
        PersistMemoryIfEnabled();
    }

    public void CopyResult()
    {
        CalculatorSnapshot snapshot = _engine.Snapshot;
        if (snapshot.IsError || string.IsNullOrEmpty(snapshot.ClipboardText))
        {
            ShowStatus("Nothing to copy while an error is shown.");
            return;
        }

        ShowStatus(_clipboard.TrySetText(snapshot.ClipboardText)
            ? "Result copied to clipboard."
            : "The clipboard is unavailable. Try again.");
    }

    public void Paste()
    {
        if (!_clipboard.TryGetText(out string? text))
        {
            ShowStatus("The clipboard is unavailable. Try again.");
            return;
        }

        if (!ClipboardNumberParser.TryParse(text, out decimal value))
        {
            ShowStatus("Clipboard does not contain a valid number.");
            return;
        }

        _engine.InputPastedValue(value);
        RefreshFromEngine();
        ShowStatus("Number pasted.");
    }

    public void ShowHistory()
    {
        TogglePanel(AppPanel.History);
    }

    public void ShowSettings()
    {
        TogglePanel(AppPanel.Settings);
    }

    public void ClosePanel()
    {
        if (_isConfirmationOpen)
        {
            return;
        }

        SetActivePanel(AppPanel.None);
    }

    public void RefreshSystemTheme()
    {
        if (Settings.Theme == ThemeMode.System)
        {
            _themeManager.Apply(ThemeMode.System);
        }
    }

    /// <summary>Called by the view on closing. Persists the last valid normal window bounds.</summary>
    public void PersistWindowPlacement(WindowPlacementSettings placement)
    {
        try
        {
            AppSettings updated = Settings.Current;
            updated.Window = placement;
            _settingsService.Save(updated);
        }
        catch (Exception)
        {
            // The window is already closing; a failed placement save must never block shutdown.
        }
    }

    private void InitializeCommands()
    {
        DigitCommand = new RelayCommand(parameter =>
        {
            if (parameter is int value)
            {
                InputDigit(value);
            }
            else if (parameter is string text && int.TryParse(text, out int parsed))
            {
                InputDigit(parsed);
            }
        });

        DecimalCommand = new RelayCommand(_ => InputDecimalPoint());

        OperatorCommand = new RelayCommand(parameter =>
        {
            if (parameter is BinaryOperator operation)
            {
                ApplyOperator(operation);
            }
            else if (parameter is string text && TryParseOperator(text, out BinaryOperator parsed))
            {
                ApplyOperator(parsed);
            }
        });

        UnaryCommand = new RelayCommand(parameter =>
        {
            if (parameter is UnaryOperation operation)
            {
                ApplyUnary(operation);
            }
            else if (parameter is string text && Enum.TryParse(text, ignoreCase: true, out UnaryOperation parsed))
            {
                ApplyUnary(parsed);
            }
        });

        EqualsCommand = new RelayCommand(_ => Calculate());
        ClearAllCommand = new RelayCommand(_ => ClearAll());
        ClearEntryCommand = new RelayCommand(_ => ClearEntry());
        BackspaceCommand = new RelayCommand(_ => Backspace());
        ToggleSignCommand = new RelayCommand(_ => ToggleSign());
        PercentCommand = new RelayCommand(_ => ApplyPercent());

        MemoryCommand = new RelayCommand(parameter =>
        {
            switch (parameter as string)
            {
                case "MC":
                    MemoryClear();
                    break;
                case "MR":
                    MemoryRecall();
                    break;
                case "M+":
                    MemoryAdd();
                    break;
                case "M−":
                case "M-":
                    MemorySubtract();
                    break;
                case "MS":
                    MemoryStore();
                    break;
            }
        });

        CopyResultCommand = new RelayCommand(_ => CopyResult());
        PasteCommand = new RelayCommand(_ => Paste());
        ToggleHistoryCommand = new RelayCommand(_ => ShowHistory());
        ToggleSettingsCommand = new RelayCommand(_ => ShowSettings());
        ClosePanelCommand = new RelayCommand(_ => ClosePanel());

        UseHistoryResultCommand = new RelayCommand(parameter =>
        {
            if (parameter is not HistoryItemViewModel item)
            {
                return;
            }

            _engine.UseHistoryValue(item.Result);
            RefreshFromEngine();
            SetActivePanel(AppPanel.None);
            ShowStatus("Result recalled from history.");
        });

        CopyHistoryResultCommand = new RelayCommand(parameter =>
        {
            if (parameter is not HistoryItemViewModel item)
            {
                return;
            }

            string text = NumberFormatter.FormatForClipboard(item.Result, _displayOptions.Precision);
            ShowStatus(_clipboard.TrySetText(text)
                ? "Result copied to clipboard."
                : "The clipboard is unavailable. Try again.");
        });

        CopyHistoryCalculationCommand = new RelayCommand(parameter =>
        {
            if (parameter is not HistoryItemViewModel item)
            {
                return;
            }

            string text = item.Expression + " " + item.ResultText;
            ShowStatus(_clipboard.TrySetText(text)
                ? "Calculation copied to clipboard."
                : "The clipboard is unavailable. Try again.");
        });

        DeleteHistoryEntryCommand = new RelayCommand(parameter =>
        {
            if (parameter is not HistoryItemViewModel item)
            {
                return;
            }

            StorageResult result = History.Delete(item);
            if (!result.Success && !string.IsNullOrWhiteSpace(result.Message))
            {
                ShowStatus(result.Message);
            }
        });

        RequestClearHistoryCommand = new RelayCommand(_ =>
        {
            if (!History.HasEntries)
            {
                return;
            }

            string message = History.Entries.Count == 1
                ? "This permanently removes 1 calculation from this device. This cannot be undone."
                : $"This permanently removes {History.Entries.Count} calculations from this device. This cannot be undone.";
            OpenConfirmation("Clear all history?", message, "Clear history", destructive: true, ClearHistoryConfirmed);
        });

        ExportHistoryCommand = new RelayCommand(_ =>
        {
            if (!History.HasEntries)
            {
                return;
            }

            string suggestedName = "NUMERA-History-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".csv";
            string? path = _fileDialogs.PickCsvExportPath(suggestedName);
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            StorageResult result = History.ExportCsv(path, _displayOptions);
            ShowStatus(result.Success
                ? "History exported as CSV."
                : result.Message ?? "History could not be exported.");
        });

        RequestResetPreferencesCommand = new RelayCommand(_ =>
        {
            OpenConfirmation(
                "Reset preferences?",
                "Theme, display, history, memory and window preferences return to their defaults. Saved history and the memory register are not deleted.",
                "Reset preferences",
                destructive: false,
                ResetPreferencesConfirmed);
        });

        ConfirmDialogCommand = new RelayCommand(_ => ConfirmDialog());
        CancelDialogCommand = new RelayCommand(_ => CancelDialog());
    }

    private void OnCalculationCompleted(object? sender, CalculationCompletedEventArgs e)
    {
        StorageResult result = History.Add(e, Settings.Current.HistoryLimit, _displayOptions);
        if (!result.Success && !string.IsNullOrWhiteSpace(result.Message))
        {
            ShowStatus(result.Message);
        }
    }

    private void OnSettingsChanged(object? sender, SettingsChangedEventArgs e)
    {
        AppSettings settings = e.Settings;
        switch (e.Change)
        {
            case SettingsChange.Theme:
                _themeManager.Apply(settings.Theme);
                break;

            case SettingsChange.AlwaysOnTop:
                OnPropertyChanged(nameof(IsPinned));
                break;

            case SettingsChange.Display:
                ApplyDisplayOptions(settings);
                break;

            case SettingsChange.HistoryLimit:
                StorageResult limitResult = History.ApplyLimit(settings.HistoryLimit);
                if (!limitResult.Success && !string.IsNullOrWhiteSpace(limitResult.Message))
                {
                    ShowStatus(limitResult.Message);
                }

                break;

            case SettingsChange.SaveHistory:
                StorageResult persistenceResult = History.SetPersistenceEnabled(settings.SaveCalculationHistory);
                if (!persistenceResult.Success && !string.IsNullOrWhiteSpace(persistenceResult.Message))
                {
                    ShowStatus(persistenceResult.Message);
                }
                else
                {
                    ShowStatus(settings.SaveCalculationHistory
                        ? "History saving is on."
                        : "History saving is off. Saved history was removed.");
                }

                break;

            case SettingsChange.SaveMemory:
                if (settings.SaveMemoryBetweenSessions)
                {
                    PersistMemoryIfEnabled();
                    ShowStatus("Memory will be saved between sessions.");
                }
                else
                {
                    StorageResult memoryResult = _memoryService.Clear();
                    ShowStatus(memoryResult.Success
                        ? "Saved memory was removed. Current memory stays available until you close NUMERA."
                        : memoryResult.Message ?? "Saved memory could not be removed.");
                }

                break;

            case SettingsChange.Reset:
                ApplyReset(settings);
                break;
        }
    }

    private void ApplyDisplayOptions(AppSettings settings)
    {
        _displayOptions = new CalculatorDisplayOptions
        {
            Precision = settings.DisplayPrecision,
            UseThousandsSeparator = settings.UseThousandsSeparator
        };
        _engine.DisplayOptions = _displayOptions;
        History.RefreshFormatting(_displayOptions);
        RefreshFromEngine();
    }

    private void ApplyReset(AppSettings settings)
    {
        bool ok = true;
        _themeManager.Apply(settings.Theme);
        OnPropertyChanged(nameof(IsPinned));
        ApplyDisplayOptions(settings);

        StorageResult limitResult = History.ApplyLimit(settings.HistoryLimit);
        if (!limitResult.Success)
        {
            ok = false;
            ShowStatus(limitResult.Message ?? "History could not be updated.");
        }

        StorageResult historyResult = History.SetPersistenceEnabled(settings.SaveCalculationHistory);
        if (!historyResult.Success)
        {
            ok = false;
            ShowStatus(historyResult.Message ?? "Saved history could not be updated.");
        }

        if (settings.SaveMemoryBetweenSessions)
        {
            PersistMemoryIfEnabled();
        }
        else
        {
            StorageResult memoryResult = _memoryService.Clear();
            if (!memoryResult.Success)
            {
                ok = false;
                ShowStatus(memoryResult.Message ?? "Saved memory could not be removed.");
            }
        }

        if (ok)
        {
            ShowStatus("Preferences reset to defaults.");
        }
    }

    private void PersistMemoryIfEnabled()
    {
        try
        {
            if (!Settings.Current.SaveMemoryBetweenSessions)
            {
                return;
            }

            CalculatorSnapshot snapshot = _engine.Snapshot;
            MemoryState state = snapshot.HasMemory
                ? new MemoryState { HasValue = true, Value = snapshot.MemoryValue }
                : MemoryState.Empty();
            StorageResult result = _memoryService.Save(state);
            if (!result.Success)
            {
                ShowStatus(result.Message ?? "Memory could not be saved.");
            }
        }
        catch (Exception)
        {
            ShowStatus("Memory could not be saved.");
        }
    }

    private void ClearHistoryConfirmed()
    {
        StorageResult result = History.ClearAll();
        ShowStatus(result.Success
            ? "History cleared."
            : result.Message ?? "History was cleared for this session, but the saved file could not be removed.");
    }

    private void ResetPreferencesConfirmed()
    {
        Settings.ResetToDefaults();
    }

    private void OpenConfirmation(string title, string message, string confirmText, bool destructive, Action action)
    {
        _pendingConfirmation = action;
        _confirmationTitle = title;
        _confirmationMessage = message;
        _confirmationConfirmText = confirmText;
        _confirmationDestructive = destructive;
        OnPropertyChanged(nameof(ConfirmationTitle));
        OnPropertyChanged(nameof(ConfirmationMessage));
        OnPropertyChanged(nameof(ConfirmationConfirmText));
        OnPropertyChanged(nameof(IsConfirmationDestructive));
        _isConfirmationOpen = true;
        OnPropertyChanged(nameof(IsConfirmationOpen));
        OnPropertyChanged(nameof(IsConfirmationClosed));
        OnPropertyChanged(nameof(IsCalculatorEnabled));
        OnPropertyChanged(nameof(IsPanelContentEnabled));
    }

    private void ConfirmDialog()
    {
        if (!_isConfirmationOpen)
        {
            return;
        }

        Action? action = _pendingConfirmation;
        CloseConfirmation();
        action?.Invoke();
    }

    private void CancelDialog()
    {
        CloseConfirmation();
    }

    private void CloseConfirmation()
    {
        _pendingConfirmation = null;
        _isConfirmationOpen = false;
        OnPropertyChanged(nameof(IsConfirmationOpen));
        OnPropertyChanged(nameof(IsConfirmationClosed));
        OnPropertyChanged(nameof(IsCalculatorEnabled));
        OnPropertyChanged(nameof(IsPanelContentEnabled));
    }

    private void TogglePanel(AppPanel panel)
    {
        if (_isConfirmationOpen)
        {
            return;
        }

        SetActivePanel(_activePanel == panel ? AppPanel.None : panel);
    }

    private void SetActivePanel(AppPanel panel)
    {
        if (_activePanel == panel)
        {
            return;
        }

        _activePanel = panel;
        OnPropertyChanged(nameof(ActivePanel));
        OnPropertyChanged(nameof(IsHistoryOpen));
        OnPropertyChanged(nameof(IsSettingsOpen));
        OnPropertyChanged(nameof(IsCalculatorEnabled));
    }

    private void RefreshFromEngine()
    {
        CalculatorSnapshot snapshot = _engine.Snapshot;

        SetDisplayProperty(ref _displayText, snapshot.DisplayText, nameof(DisplayText));
        SetDisplayProperty(ref _secondaryText, snapshot.SecondaryText, nameof(SecondaryText));
        SetDisplayProperty(ref _isError, snapshot.IsError, nameof(IsError));
        SetDisplayProperty(ref _errorDetail, snapshot.ErrorDetail, nameof(ErrorDetail));

        double fontSize = CalculateDisplayFontSize(snapshot.DisplayText, snapshot.IsError);
        if (Math.Abs(_displayFontSize - fontSize) > 0.001)
        {
            _displayFontSize = fontSize;
            OnPropertyChanged(nameof(DisplayFontSize));
        }

        string accessibleName = snapshot.IsError
            ? "Error. " + snapshot.DisplayText + ". " + snapshot.ErrorDetail
            : string.IsNullOrEmpty(snapshot.SecondaryText)
                ? "Result " + snapshot.DisplayText
                : "Result " + snapshot.DisplayText + ". " + snapshot.SecondaryText;
        SetDisplayProperty(ref _displayAccessibleName, accessibleName, nameof(DisplayAccessibleName));

        SetDisplayProperty(ref _hasMemory, snapshot.HasMemory, nameof(HasMemory));
        string memoryText = snapshot.HasMemory ? snapshot.MemoryText : string.Empty;
        SetDisplayProperty(ref _memoryText, memoryText, nameof(MemoryText));
        SetDisplayProperty(ref _memoryTooltip, snapshot.HasMemory ? "Memory: " + snapshot.MemoryText : string.Empty, nameof(MemoryTooltip));
        SetDisplayProperty(ref _memoryAccessibleName, snapshot.HasMemory ? "Memory contains " + snapshot.MemoryText : "Memory empty", nameof(MemoryAccessibleName));
    }

    private void SetDisplayProperty<T>(ref T field, T value, string propertyName)
    {
        if (!EqualityComparer<T>.Default.Equals(field, value))
        {
            field = value;
            OnPropertyChanged(propertyName);
        }
    }

    private void ShowStatus(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        _statusTimer?.Cancel();
        _statusTimer?.Dispose();
        _statusTimer = new CancellationTokenSource();
        CancellationToken token = _statusTimer.Token;

        _statusMessage = message;
        OnPropertyChanged(nameof(StatusMessage));
        OnPropertyChanged(nameof(HasStatusMessage));
        _ = ClearStatusAfterDelayAsync(message, token);
    }

    private async Task ClearStatusAfterDelayAsync(string message, CancellationToken token)
    {
        try
        {
            await Task.Delay(2800, token).ConfigureAwait(true);
            if (!token.IsCancellationRequested && string.Equals(_statusMessage, message, StringComparison.Ordinal))
            {
                _statusMessage = string.Empty;
                OnPropertyChanged(nameof(StatusMessage));
                OnPropertyChanged(nameof(HasStatusMessage));
            }
        }
        catch (OperationCanceledException)
        {
            // A newer status message replaced this one.
        }
    }

    private static bool TryParseOperator(string text, out BinaryOperator operation)
    {
        switch (text)
        {
            case "+":
            case "Add":
                operation = BinaryOperator.Add;
                return true;
            case "-":
            case "−":
            case "Subtract":
                operation = BinaryOperator.Subtract;
                return true;
            case "*":
            case "×":
            case "Multiply":
                operation = BinaryOperator.Multiply;
                return true;
            case "/":
            case "÷":
            case "Divide":
                operation = BinaryOperator.Divide;
                return true;
            default:
                operation = default;
                return false;
        }
    }

    private static double CalculateDisplayFontSize(string text, bool isError)
    {
        int length = text?.Length ?? 0;
        if (isError)
        {
            return length <= 16 ? 25 : 21;
        }

        return length switch
        {
            <= 9 => 54,
            <= 11 => 48,
            <= 13 => 43,
            <= 16 => 37,
            <= 20 => 32,
            <= 26 => 27,
            <= 32 => 22,
            <= 38 => 19,
            _ => 17
        };
    }
}
