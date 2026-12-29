using System.Collections.ObjectModel;
using System.Globalization;
using Numera.Core.Calculations;
using Numera.Core.Formatting;
using Numera.Core.Models;
using Numera.Core.Services;

namespace Numera.Desktop.ViewModels;

public sealed class HistoryItemViewModel : ObservableObject
{
    private CalculatorDisplayOptions _options;
    private string _resultText = "0";
    private string _timestampText = string.Empty;
    private string _timestampTooltip = string.Empty;

    public HistoryItemViewModel(HistoryEntry entry, CalculatorDisplayOptions options)
    {
        Entry = entry.Clone();
        _options = options.Normalize();
        RefreshFormatting(_options);
        FormatTimestamp();
    }

    public HistoryEntry Entry { get; }

    public string Id => Entry.Id;

    public string Expression => Entry.Expression;

    public decimal Result => Entry.Result;

    public string ResultText
    {
        get => _resultText;
        private set => SetProperty(ref _resultText, value);
    }

    public string TimestampText
    {
        get => _timestampText;
        private set => SetProperty(ref _timestampText, value);
    }

    public string TimestampTooltip
    {
        get => _timestampTooltip;
        private set => SetProperty(ref _timestampTooltip, value);
    }

    public string AccessibleSummary => Expression + " " + ResultText + ". " + TimestampTooltip + ".";

    public string UseAccessibleName => "Use result " + ResultText;

    public string CopyResultAccessibleName => "Copy result " + ResultText;

    public string CopyCalculationAccessibleName => "Copy calculation " + Expression + " " + ResultText;

    public string DeleteAccessibleName => "Delete calculation " + Expression + " " + ResultText;

    public void RefreshFormatting(CalculatorDisplayOptions options)
    {
        _options = options.Normalize();
        ResultText = NumberFormatter.Format(Entry.Result, _options.Precision, _options.UseThousandsSeparator);
        OnPropertyChanged(nameof(AccessibleSummary));
        OnPropertyChanged(nameof(UseAccessibleName));
        OnPropertyChanged(nameof(CopyResultAccessibleName));
        OnPropertyChanged(nameof(CopyCalculationAccessibleName));
        OnPropertyChanged(nameof(DeleteAccessibleName));
    }

    private void FormatTimestamp()
    {
        DateTimeOffset local = Entry.TimestampUtc.ToLocalTime();
        TimestampText = local.ToString("MMM d, yyyy · HH:mm", CultureInfo.InvariantCulture);
        TimestampTooltip = local.ToString("dddd, MMMM d, yyyy 'at' HH:mm:ss zzz", CultureInfo.InvariantCulture);
    }
}

/// <summary>Presentation model for the history panel. All persistence rules stay in HistoryService.</summary>
public sealed class HistoryPanelViewModel : ObservableObject
{
    private readonly HistoryService _service;
    private CalculatorDisplayOptions _options = CalculatorDisplayOptions.Default;
    private int _limit = HistoryLimits.Default;

    public HistoryPanelViewModel(HistoryService service)
    {
        _service = service;
    }

    public ObservableCollection<HistoryItemViewModel> Entries { get; } = new();

    public bool IsEmpty => Entries.Count == 0;

    public bool HasEntries => Entries.Count > 0;

    public string CountText => Entries.Count switch
    {
        0 => "No saved calculations",
        1 => "1 calculation",
        _ => Entries.Count + " calculations"
    };

    public StorageResult Initialize(int limit, CalculatorDisplayOptions options)
    {
        _options = options.Normalize();
        _limit = HistoryLimits.Normalize(limit);
        StorageResult result = _service.Load(_limit);
        Rebuild();
        return result;
    }

    public StorageResult Add(CalculationCompletedEventArgs calculation, int limit, CalculatorDisplayOptions options)
    {
        _options = options.Normalize();
        _limit = HistoryLimits.Normalize(limit);
        HistoryEntry entry = HistoryEntry.Create(calculation.Expression, calculation.Result, DateTimeOffset.UtcNow);
        StorageResult result = _service.Add(entry, _limit);

        if (_service.Entries.Any(existing => string.Equals(existing.Id, entry.Id, StringComparison.Ordinal)))
        {
            Entries.Insert(0, new HistoryItemViewModel(entry, _options));
            while (Entries.Count > _limit)
            {
                Entries.RemoveAt(Entries.Count - 1);
            }

            RaiseCountChanged();
        }

        return result;
    }

    public StorageResult Delete(HistoryItemViewModel item)
    {
        StorageResult result = _service.Delete(item.Id);
        if (!_service.Entries.Any(existing => string.Equals(existing.Id, item.Id, StringComparison.Ordinal)))
        {
            Entries.Remove(item);
            RaiseCountChanged();
        }

        return result;
    }

    public StorageResult ClearAll()
    {
        StorageResult result = _service.Clear();
        Rebuild();
        return result;
    }

    public StorageResult ApplyLimit(int limit)
    {
        _limit = HistoryLimits.Normalize(limit);
        StorageResult result = _service.ApplyLimit(_limit);
        while (Entries.Count > _limit)
        {
            Entries.RemoveAt(Entries.Count - 1);
        }

        RaiseCountChanged();
        return result;
    }

    public StorageResult SetPersistenceEnabled(bool enabled)
    {
        return _service.SetPersistenceEnabled(enabled);
    }

    public void RefreshFormatting(CalculatorDisplayOptions options)
    {
        _options = options.Normalize();
        foreach (HistoryItemViewModel item in Entries)
        {
            item.RefreshFormatting(_options);
        }
    }

    public StorageResult ExportCsv(string path, CalculatorDisplayOptions options)
    {
        return _service.ExportCsv(path, options);
    }

    private void Rebuild()
    {
        Entries.Clear();
        foreach (HistoryEntry entry in _service.Entries)
        {
            Entries.Add(new HistoryItemViewModel(entry, _options));
        }

        RaiseCountChanged();
    }

    private void RaiseCountChanged()
    {
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasEntries));
        OnPropertyChanged(nameof(CountText));
    }
}
