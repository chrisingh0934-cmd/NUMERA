using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using Numera.Core.Calculations;
using Numera.Core.Models;
using Numera.Core.Services;
using Numera.Desktop.Services;
using Numera.Desktop.ViewModels;
using Numera.Desktop.Views;

namespace Numera.Desktop;

public partial class App : Application
{
    private const long MaxCrashLogBytes = 128 * 1024;

    private bool _recoveryDialogShown;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        try
        {
            ComposeAndShowMainWindow();
        }
        catch (Exception ex)
        {
            WriteCrashLog("Startup", ex);
            MessageBox.Show(
                "NUMERA could not start.\n\n" + ex.Message + "\n\nA local diagnostic record was written to:\n" + AppPaths.CrashLogPath,
                "NUMERA",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private void ComposeAndShowMainWindow()
    {
        var settingsService = new SettingsService();
        AppSettings settings = settingsService.Load();

        var historyService = new HistoryService(null, settings.SaveCalculationHistory);
        var memoryService = new MemoryService();
        var themeManager = new ThemeManager();
        themeManager.Apply(settings.Theme);

        var engine = new CalculatorEngine();
        var clipboard = new WindowsClipboardService();
        var fileDialogs = new WindowsFileDialogService();

        var mainViewModel = new MainViewModel(
            engine,
            settingsService,
            historyService,
            memoryService,
            themeManager,
            clipboard,
            fileDialogs,
            settings);

        var window = new MainWindow(mainViewModel, themeManager);
        MainWindow = window;
        window.Show();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        WriteCrashLog("UI", e.Exception);
        e.Handled = true;

        if (!_recoveryDialogShown)
        {
            _recoveryDialogShown = true;
            try
            {
                MessageBox.Show(
                    "NUMERA encountered an unexpected problem and recovered.\n\nIf the window behaves incorrectly, close and reopen NUMERA. A local diagnostic record was written to:\n" + AppPaths.CrashLogPath,
                    "NUMERA",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (Exception)
            {
                // Never let the recovery dialog itself cause a second failure.
            }
        }
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            WriteCrashLog("Background", exception);
        }
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        WriteCrashLog("Task", e.Exception);
        e.SetObserved();
    }

    private static void WriteCrashLog(string source, Exception exception)
    {
        try
        {
            Directory.CreateDirectory(AppPaths.LogsDirectory);
            string path = AppPaths.CrashLogPath;

            try
            {
                if (File.Exists(path) && new FileInfo(path).Length > MaxCrashLogBytes)
                {
                    string oldPath = Path.Combine(AppPaths.LogsDirectory, "crash.old.log");
                    File.Move(path, oldPath, overwrite: true);
                }
            }
            catch (Exception)
            {
                // Keep appending when rotation fails.
            }

            var builder = new StringBuilder();
            builder.Append('[')
                .Append(DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz"))
                .Append("] ")
                .Append(source)
                .AppendLine()
                .AppendLine(exception.ToString())
                .AppendLine();

            File.AppendAllText(path, builder.ToString(), Encoding.UTF8);
        }
        catch (Exception)
        {
            // Diagnostics must never throw.
        }
    }
}
