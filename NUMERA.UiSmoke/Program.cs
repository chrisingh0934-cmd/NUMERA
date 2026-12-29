using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Numera.Core.Calculations;
using Numera.Core.Models;
using Numera.Core.Services;
using Numera.Desktop;
using Numera.Desktop.Services;
using Numera.Desktop.ViewModels;
using Numera.Desktop.Views;

namespace Numera.UiSmoke;

/// <summary>
/// Windows-only UI smoke harness. It loads the real WPF application resources, creates and shows MainWindow,
/// drives the view model, opens each panel and saves rendered PNGs of the client area.
/// This harness cannot run on Linux; it runs on the GitHub Actions windows-latest runner.
/// </summary>
internal static class Program
{
    private static readonly List<string> Log = new();
    private static readonly List<string> Failures = new();
    private static string _outDir = "ui-smoke-output";
    private static Exception? _dispatcherError;

    [STAThread]
    private static int Main(string[] args)
    {
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--out")
            {
                _outDir = args[i + 1];
            }
        }

        Directory.CreateDirectory(_outDir);
        int exitCode;

        try
        {
            Run();
        }
        catch (Exception ex)
        {
            Failures.Add("Unhandled exception: " + Flatten(ex));
        }
        finally
        {
            foreach (string failure in Failures)
            {
                Log.Add("FAILURE: " + failure);
            }

            Log.Add(Failures.Count == 0 ? "RESULT: PASS" : "RESULT: FAIL (" + Failures.Count + " failure(s))");
            try
            {
                File.WriteAllLines(Path.Combine(_outDir, "result.txt"), Log, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Could not write result.txt: " + ex.Message);
            }

            Console.WriteLine(string.Join(Environment.NewLine, Log));
            exitCode = Failures.Count == 0 ? 0 : 1;
        }

        return exitCode;
    }

    private static void Run()
    {
        Log.Add("OS: " + Environment.OSVersion + " | 64-bit process: " + Environment.Is64BitProcess);
        Log.Add("Runtime: " + Environment.Version);
        Log.Add("Data directory: " + AppPaths.DataDirectory);

        try
        {
            if (Directory.Exists(AppPaths.DataDirectory))
            {
                Directory.Delete(AppPaths.DataDirectory, recursive: true);
            }
        }
        catch (Exception ex)
        {
            Log.Add("Data cleanup skipped: " + ex.Message);
        }

        var app = new App
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown
        };
        app.DispatcherUnhandledException += (_, e) =>
        {
            _dispatcherError = e.Exception;
            e.Handled = true;
            Log.Add("Dispatcher exception captured: " + e.Exception.GetType().Name);
        };

        app.InitializeComponent();
        Log.Add("STEP OK: App.InitializeComponent (application resources loaded)");

        var settingsService = new SettingsService();
        AppSettings settings = settingsService.Load();
        var historyService = new HistoryService(null, settings.SaveCalculationHistory);
        var memoryService = new MemoryService();
        var themeManager = new ThemeManager();
        themeManager.Apply(ThemeMode.Dark);
        var engine = new CalculatorEngine();
        var clipboard = new WindowsClipboardService();
        var fileDialogs = new WindowsFileDialogService();

        var vm = new MainViewModel(
            engine,
            settingsService,
            historyService,
            memoryService,
            themeManager,
            clipboard,
            fileDialogs,
            settings);
        Log.Add("STEP OK: services and MainViewModel constructed");

        var window = new MainWindow(vm, themeManager);
        app.MainWindow = window;
        Log.Add("STEP OK: MainWindow XAML loaded");

        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = 80;
        window.Top = 60;
        window.Width = 404;
        window.Height = 620;
        window.Show();
        Pump(350);
        Log.Add("STEP OK: MainWindow.Show");

        Check(window.ActualWidth >= 344 && window.ActualHeight >= 560,
            $"Window size is {window.ActualWidth:0}x{window.ActualHeight:0}");
        Check(vm.DisplayText == "0", "Initial display is 0 (got '" + vm.DisplayText + "')");

        Compute(vm, "2", BinaryOperator.Add, "2", 4);
        Compute(vm, "10", BinaryOperator.Subtract, "15", -5);
        Compute(vm, "12", BinaryOperator.Multiply, "12", 144);
        Compute(vm, "100", BinaryOperator.Divide, "4", 25);
        vm.InputDigit(0); vm.InputDecimalPoint(); vm.InputDigit(1);
        vm.ApplyOperator(BinaryOperator.Add);
        vm.InputDigit(0); vm.InputDecimalPoint(); vm.InputDigit(2);
        vm.Calculate();
        Check(vm.DisplayText == "0.3", "0.1 + 0.2 = 0.3 (got '" + vm.DisplayText + "')");

        vm.ClearAll();
        vm.InputDigit(2); vm.InputDigit(0); vm.InputDigit(0);
        vm.ApplyOperator(BinaryOperator.Add);
        vm.InputDigit(1); vm.InputDigit(0); vm.ApplyPercent(); vm.Calculate();
        Check(vm.DisplayText == "220", "200 + 10% = 220 (got '" + vm.DisplayText + "')");

        vm.ClearAll();
        vm.InputDigit(5); vm.ApplyOperator(BinaryOperator.Add); vm.InputDigit(2); vm.Calculate();
        vm.Calculate(); vm.Calculate();
        Check(vm.DisplayText == "11", "5 + 2 = = = ends at 11 (got '" + vm.DisplayText + "')");

        vm.ClearAll();
        vm.InputDigit(8); vm.InputDigit(1); vm.ApplyUnary(UnaryOperation.SquareRoot);
        Check(vm.DisplayText == "9", "Square root of 81 = 9 (got '" + vm.DisplayText + "')");

        vm.ClearAll();
        vm.InputDigit(4); vm.MemoryStore();
        Check(vm.HasMemory, "Memory badge is active after MS");
        vm.ClearAll();
        vm.MemoryRecall();
        Check(vm.DisplayText == "4", "Memory recall returns 4 (got '" + vm.DisplayText + "')");

        vm.ClearAll();
        vm.InputDigit(8); vm.ApplyOperator(BinaryOperator.Divide); vm.InputDigit(0); vm.Calculate();
        Check(vm.IsError, "8 / 0 enters an error state");
        Pump(80);
        Render(window, "05-error-dark.png");
        vm.InputDigit(2);
        Check(!vm.IsError && vm.DisplayText == "2", "Digit entry recovers from an error");

        vm.Settings.UseThousandsSeparator = true;
        vm.ClearAll();
        vm.InputDigit(1); vm.InputDigit(2); vm.ApplyOperator(BinaryOperator.Multiply);
        vm.InputDigit(1); vm.InputDigit(2); vm.Calculate();
        Pump(200);
        Render(window, "01-calculator-dark.png");

        vm.ShowHistory();
        Pump(450);
        Check(vm.IsHistoryOpen, "History panel is open");
        Render(window, "02-history-dark.png");
        vm.ClosePanel();
        Pump(300);

        vm.Settings.Theme = ThemeMode.Light;
        Pump(450);
        Render(window, "03-calculator-light.png");

        vm.ShowHistory();
        Pump(450);
        Render(window, "04-history-light.png");
        vm.ClosePanel();
        Pump(300);

        vm.ShowSettings();
        Pump(450);
        Check(vm.IsSettingsOpen, "Settings panel is open");
        Render(window, "06-settings-light-top.png");
        ScrollViewer? settingsScroller = FindDescendant<ScrollViewer>(window);
        if (settingsScroller is not null)
        {
            settingsScroller.ScrollToVerticalOffset(settingsScroller.ScrollableHeight);
            Pump(250);
            Render(window, "07-settings-light-lower.png");
        }
        else
        {
            Log.Add("No ScrollViewer found for the settings lower screenshot");
        }

        vm.RequestResetPreferencesCommand.Execute(null);
        Pump(300);
        Check(vm.IsConfirmationOpen, "Reset confirmation is open");
        Render(window, "08-confirmation-light.png");
        vm.CancelDialogCommand.Execute(null);
        Pump(200);
        vm.ClosePanel();
        Pump(300);

        vm.Settings.Theme = ThemeMode.Dark;
        Pump(400);
        vm.ShowSettings();
        Pump(450);
        Render(window, "09-settings-dark-top.png");
        vm.ClosePanel();
        Pump(250);

        vm.Settings.Theme = ThemeMode.System;
        Pump(350);
        Log.Add("STEP OK: System theme resolved to " + themeManager.EffectiveTheme);

        window.Close();
        Pump(150);
        Log.Add("STEP OK: window closed and placement persisted");

        Check(themeManager.EffectiveTheme is ThemeMode.Dark or ThemeMode.Light, "Effective theme is concrete");
        Log.Add("Screenshots written to " + Path.GetFullPath(_outDir));
    }

    private static void Compute(MainViewModel vm, string left, BinaryOperator op, string right, decimal expected)
    {
        vm.ClearAll();
        foreach (char c in left)
        {
            vm.InputDigit(c - '0');
        }

        vm.ApplyOperator(op);
        foreach (char c in right)
        {
            vm.InputDigit(c - '0');
        }

        vm.Calculate();
        string expectedText = expected.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Check(vm.DisplayText == expectedText,
            $"{left} {op} {right} = {expectedText} (got '{vm.DisplayText}')");
    }

    private static void Check(bool condition, string description)
    {
        if (condition)
        {
            Log.Add("CHECK OK: " + description);
        }
        else
        {
            Failures.Add(description);
            Log.Add("CHECK FAILED: " + description);
        }
    }

    private static void Pump(int milliseconds)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(milliseconds)
        };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            frame.Continue = false;
        };
        timer.Start();
        Dispatcher.PushFrame(frame);
        ThrowIfDispatcherError();
    }

    private static void ThrowIfDispatcherError()
    {
        if (_dispatcherError is not null)
        {
            Exception error = _dispatcherError;
            _dispatcherError = null;
            throw new InvalidOperationException("Dispatcher reported an unhandled exception.", error);
        }
    }

    private static T? FindDescendant<T>(DependencyObject parent) where T : DependencyObject
    {
        int count = VisualTreeHelper.GetChildrenCount(parent);
        for (int i = 0; i < count; i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);
            if (child is T typed)
            {
                return typed;
            }

            T? nested = FindDescendant<T>(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private static void Render(Window window, string fileName)
    {
        if (window.Content is not FrameworkElement root)
        {
            Failures.Add("Window content is not a FrameworkElement; cannot render " + fileName);
            return;
        }

        root.UpdateLayout();
        double width = root.ActualWidth > 0 ? root.ActualWidth : window.ActualWidth;
        double height = root.ActualHeight > 0 ? root.ActualHeight : window.ActualHeight;
        if (width <= 0 || height <= 0)
        {
            Failures.Add($"Cannot render {fileName}: invalid size {width}x{height}");
            return;
        }

        const double scale = 2.0;
        var bitmap = new RenderTargetBitmap(
            (int)Math.Round(width * scale),
            (int)Math.Round(height * scale),
            96.0 * scale,
            96.0 * scale,
            PixelFormats.Pbgra32);
        bitmap.Render(root);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        string path = Path.Combine(_outDir, fileName);
        using (FileStream stream = File.Create(path))
        {
            encoder.Save(stream);
        }

        Log.Add($"RENDER OK: {fileName} ({bitmap.PixelWidth}x{bitmap.PixelHeight}, root {width:0.#}x{height:0.#})");
    }

    private static string Flatten(Exception exception)
    {
        var builder = new StringBuilder();
        int depth = 0;
        for (Exception? current = exception; current is not null && depth < 12; current = current.InnerException, depth++)
        {
            builder.AppendLine();
            builder.Append("[").Append(depth).Append("] ").AppendLine(current.GetType().FullName);
            builder.AppendLine("Message: " + current.Message);
            builder.AppendLine(current.StackTrace ?? "(no stack trace)");
        }

        return builder.ToString();
    }
}
