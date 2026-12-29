using Microsoft.Win32;

namespace Numera.Desktop.Services;

public interface IFileDialogService
{
    string? PickCsvExportPath(string suggestedFileName);
}

public sealed class WindowsFileDialogService : IFileDialogService
{
    public string? PickCsvExportPath(string suggestedFileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export calculation history",
            Filter = "CSV file (*.csv)|*.csv|All files (*.*)|*.*",
            DefaultExt = ".csv",
            AddExtension = true,
            OverwritePrompt = true,
            RestoreDirectory = true,
            FileName = suggestedFileName
        };

        bool? result = System.Windows.Application.Current?.MainWindow is { } owner
            ? dialog.ShowDialog(owner)
            : dialog.ShowDialog();

        return result == true ? dialog.FileName : null;
    }
}
