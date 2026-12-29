using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using Numera.Core.Calculations;
using Numera.Core.Models;
using Numera.Core.Services;
using Numera.Desktop.Services;
using Numera.Desktop.ViewModels;

namespace Numera.Desktop.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly ThemeManager _themeManager;

    private AppPanel _currentPanel = AppPanel.None;
    private bool _systemEventsSubscribed;
    private IInputElement? _focusBeforeConfirmation;

    public MainWindow(MainViewModel viewModel, ThemeManager themeManager)
    {
        _vm = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        _themeManager = themeManager ?? throw new ArgumentNullException(nameof(themeManager));

        InitializeComponent();
        DataContext = _vm;

        _themeManager.ThemeChanged += OnThemeChanged;
        _vm.PropertyChanged += OnViewModelPropertyChanged;

        ApplyInitialPlacement();
    }

    // ---------------------------------------------------------------------
    // Window placement
    // ---------------------------------------------------------------------

    private void ApplyInitialPlacement()
    {
        try
        {
            var monitor = new MonitorBounds(
                SystemParameters.VirtualScreenLeft,
                SystemParameters.VirtualScreenTop,
                SystemParameters.VirtualScreenWidth,
                SystemParameters.VirtualScreenHeight);

            WindowPlacementSettings restored = WindowPlacementHelper.Restore(_vm.Settings.Current.Window, monitor);
            Width = restored.Width;
            Height = restored.Height;
            Left = restored.Left;
            Top = restored.Top;

            if (restored.IsMaximized)
            {
                WindowState = WindowState.Maximized;
            }
        }
        catch (Exception)
        {
            // Keep the XAML defaults when placement cannot be restored.
            Width = 404;
            Height = 620;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        try
        {
            Rect bounds = WindowState == WindowState.Normal
                ? new Rect(Left, Top, ActualWidth > 0 ? ActualWidth : Width, ActualHeight > 0 ? ActualHeight : Height)
                : RestoreBounds;

            if (bounds.IsEmpty
                || double.IsNaN(bounds.Left) || double.IsNaN(bounds.Top)
                || double.IsNaN(bounds.Width) || double.IsNaN(bounds.Height)
                || double.IsInfinity(bounds.Left) || double.IsInfinity(bounds.Top)
                || double.IsInfinity(bounds.Width) || double.IsInfinity(bounds.Height)
                || bounds.Width <= 0 || bounds.Height <= 0)
            {
                bounds = new Rect(Left, Top, Width, Height);
            }

            var placement = new WindowPlacementSettings
            {
                HasSavedPlacement = true,
                Left = bounds.Left,
                Top = bounds.Top,
                Width = bounds.Width,
                Height = bounds.Height,
                IsMaximized = WindowState == WindowState.Maximized
            };

            _vm.PersistWindowPlacement(placement);
        }
        catch (Exception)
        {
            // Never block shutdown because placement could not be saved.
        }
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        _themeManager.ThemeChanged -= OnThemeChanged;
        _vm.PropertyChanged -= OnViewModelPropertyChanged;

        if (_systemEventsSubscribed)
        {
            try
            {
                SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            }
            catch (Exception)
            {
                // SystemEvents may already be shutting down.
            }

            _systemEventsSubscribed = false;
        }
    }

    // ---------------------------------------------------------------------
    // Window chrome
    // ---------------------------------------------------------------------

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        try
        {
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
            _systemEventsSubscribed = true;
        }
        catch (Exception)
        {
            // Live theme updates on activation still work when SystemEvents is unavailable.
        }
    }

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        UpdateWindowStateVisuals();
        CalculatorRoot.Focus();
    }

    private void OnWindowActivated(object? sender, EventArgs e)
    {
        _vm.RefreshSystemTheme();
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        UpdateWindowStateVisuals();
    }

    private void UpdateWindowStateVisuals()
    {
        bool maximized = WindowState == WindowState.Maximized;
        MaximizeIcon.Visibility = maximized ? Visibility.Collapsed : Visibility.Visible;
        RestoreIcon.Visibility = maximized ? Visibility.Visible : Visibility.Collapsed;

        string tip = maximized ? "Restore" : "Maximize";
        MaximizeButton.ToolTip = tip;
        System.Windows.Automation.AutomationProperties.SetName(MaximizeButton, tip);
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void OnMaximizeClick(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category != UserPreferenceCategory.General
            && e.Category != UserPreferenceCategory.Color
            && e.Category != UserPreferenceCategory.VisualStyle
            && e.Category != UserPreferenceCategory.Window)
        {
            return;
        }

        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished)
        {
            return;
        }

        try
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => _vm.RefreshSystemTheme()));
        }
        catch (Exception)
        {
            // Ignore preference notifications during shutdown.
        }
    }

    // ---------------------------------------------------------------------
    // Theme transition
    // ---------------------------------------------------------------------

    private void OnThemeChanged(object? sender, ThemeChangedEventArgs e)
    {
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished)
        {
            return;
        }

        void ApplyFade()
        {
            if (!MotionPreferences.IsEnabled || !IsLoaded)
            {
                ThemeFadeOverlay.BeginAnimation(OpacityProperty, null);
                ThemeFadeOverlay.Opacity = 0;
                return;
            }

            ThemeFadeOverlay.Background = new SolidColorBrush(e.PreviousBackgroundColor);
            var fade = new DoubleAnimation(1, 0, new Duration(TimeSpan.FromMilliseconds(170)))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.Stop
            };
            ThemeFadeOverlay.BeginAnimation(OpacityProperty, fade);
        }

        if (Dispatcher.CheckAccess())
        {
            ApplyFade();
        }
        else
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(ApplyFade));
        }
    }

    // ---------------------------------------------------------------------
    // View-model events: panels and confirmation dialog
    // ---------------------------------------------------------------------

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.ActivePanel))
        {
            UpdatePanels(animate: true);
        }
        else if (e.PropertyName == nameof(MainViewModel.IsConfirmationOpen))
        {
            UpdateConfirmation(animate: true);
        }
        else if (e.PropertyName == nameof(MainViewModel.StatusMessage))
        {
            AnimateToast();
        }
    }

    private void AnimateToast()
    {
        if (!IsLoaded || !_vm.HasStatusMessage || !MotionPreferences.IsEnabled)
        {
            return;
        }

        var fade = new DoubleAnimation(0.35, 1, new Duration(TimeSpan.FromMilliseconds(130)))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop
        };
        ToastHost.BeginAnimation(OpacityProperty, fade);
    }

    private void UpdatePanels(bool animate)
    {
        AppPanel previous = _currentPanel;
        AppPanel target = _vm.ActivePanel;
        _currentPanel = target;

        if (target == AppPanel.History)
        {
            if (SettingsHost.Visibility == Visibility.Visible)
            {
                HidePanel(SettingsHost, SettingsTranslate, animate: false);
            }

            ShowPanel(HistoryHost, HistoryTranslate, animate);
            FocusPanelCloseButton(AppPanel.History);
        }
        else if (target == AppPanel.Settings)
        {
            if (HistoryHost.Visibility == Visibility.Visible)
            {
                HidePanel(HistoryHost, HistoryTranslate, animate: false);
            }

            ShowPanel(SettingsHost, SettingsTranslate, animate);
            FocusPanelCloseButton(AppPanel.Settings);
        }
        else
        {
            if (HistoryHost.Visibility == Visibility.Visible)
            {
                HidePanel(HistoryHost, HistoryTranslate, animate);
            }

            if (SettingsHost.Visibility == Visibility.Visible)
            {
                HidePanel(SettingsHost, SettingsTranslate, animate);
            }

            if (previous == AppPanel.History)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => HistoryButton.Focus()));
            }
            else if (previous == AppPanel.Settings)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => SettingsButton.Focus()));
            }
            else
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => CalculatorRoot.Focus()));
            }
        }
    }

    private void FocusPanelCloseButton(AppPanel panel)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (_vm.IsConfirmationOpen || _vm.ActivePanel != panel)
            {
                return;
            }

            if (panel == AppPanel.History)
            {
                HistoryView.FocusCloseButton();
            }
            else if (panel == AppPanel.Settings)
            {
                SettingsView.FocusCloseButton();
            }
        }));
    }

    private void ShowPanel(FrameworkElement host, TranslateTransform translate, bool animate)
    {
        host.BeginAnimation(OpacityProperty, null);
        translate.BeginAnimation(TranslateTransform.XProperty, null);

        host.Visibility = Visibility.Visible;
        host.IsHitTestVisible = true;
        translate.X = 0;
        host.Opacity = 1;

        if (!animate || !MotionPreferences.IsEnabled || !IsLoaded)
        {
            return;
        }

        var slide = new DoubleAnimation(30, 0, MotionPreferences.Duration(170))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop
        };
        var fade = new DoubleAnimation(0, 1, MotionPreferences.Duration(170))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop
        };
        translate.BeginAnimation(TranslateTransform.XProperty, slide);
        host.BeginAnimation(OpacityProperty, fade);
    }

    private void HidePanel(FrameworkElement host, TranslateTransform translate, bool animate)
    {
        host.IsHitTestVisible = false;
        host.BeginAnimation(OpacityProperty, null);
        translate.BeginAnimation(TranslateTransform.XProperty, null);

        if (!animate || !MotionPreferences.IsEnabled || host.Visibility != Visibility.Visible)
        {
            host.Visibility = Visibility.Collapsed;
            translate.X = 0;
            host.Opacity = 1;
            return;
        }

        // Base values are the hidden end state. FillBehavior.Stop returns to them when the animation finishes.
        translate.X = 24;
        host.Opacity = 0;

        var slide = new DoubleAnimation(0, 24, MotionPreferences.Duration(130))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn },
            FillBehavior = FillBehavior.Stop
        };
        var fade = new DoubleAnimation(1, 0, MotionPreferences.Duration(130))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn },
            FillBehavior = FillBehavior.Stop
        };
        slide.Completed += (_, _) => CompleteHidePanel(host, translate);
        translate.BeginAnimation(TranslateTransform.XProperty, slide);
        host.BeginAnimation(OpacityProperty, fade);
    }

    private void CompleteHidePanel(FrameworkElement host, TranslateTransform translate)
    {
        bool stillActive = (ReferenceEquals(host, HistoryHost) && _vm.ActivePanel == AppPanel.History)
            || (ReferenceEquals(host, SettingsHost) && _vm.ActivePanel == AppPanel.Settings);
        if (stillActive)
        {
            return;
        }

        host.Visibility = Visibility.Collapsed;
        host.BeginAnimation(OpacityProperty, null);
        translate.BeginAnimation(TranslateTransform.XProperty, null);
        translate.X = 0;
        host.Opacity = 1;
    }

    private void UpdateConfirmation(bool animate)
    {
        if (_vm.IsConfirmationOpen)
        {
            _focusBeforeConfirmation = Keyboard.FocusedElement;
            ConfirmDialog.Visibility = Visibility.Visible;

            if (animate && MotionPreferences.IsEnabled && IsLoaded)
            {
                ConfirmDialog.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, MotionPreferences.Duration(120))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                    FillBehavior = FillBehavior.Stop
                });
            }
            else
            {
                ConfirmDialog.BeginAnimation(OpacityProperty, null);
            }

            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                if (_vm.IsConfirmationOpen)
                {
                    ConfirmDialog.FocusCancelButton();
                }
            }));
            return;
        }

        ConfirmDialog.Visibility = Visibility.Collapsed;
        ConfirmDialog.BeginAnimation(OpacityProperty, null);

        IInputElement? restoreFocus = _focusBeforeConfirmation;
        _focusBeforeConfirmation = null;

        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (restoreFocus is UIElement element && element.IsVisible && element.IsEnabled)
            {
                element.Focus();
                return;
            }

            switch (_vm.ActivePanel)
            {
                case AppPanel.History:
                    HistoryView.FocusCloseButton();
                    break;
                case AppPanel.Settings:
                    SettingsView.FocusCloseButton();
                    break;
                default:
                    CalculatorRoot.Focus();
                    break;
            }
        }));
    }

    // ---------------------------------------------------------------------
    // Keyboard routing
    // ---------------------------------------------------------------------

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        ModifierKeys modifiers = Keyboard.Modifiers;
        bool ctrl = modifiers.HasFlag(ModifierKeys.Control);
        bool shift = modifiers.HasFlag(ModifierKeys.Shift);
        bool alt = modifiers.HasFlag(ModifierKeys.Alt);

        // Always allow the system close shortcut.
        if (key == Key.F4 && alt)
        {
            return;
        }

        // Confirmation dialog: keep keyboard focus inside the dialog while it is open.
        if (_vm.IsConfirmationOpen)
        {
            if (key == Key.Escape)
            {
                _vm.CancelDialogCommand.Execute(null);
                e.Handled = true;
            }
            else if (key == Key.Enter)
            {
                if (ConfirmDialog.IsCancelButtonFocused)
                {
                    _vm.CancelDialogCommand.Execute(null);
                }
                else
                {
                    _vm.ConfirmDialogCommand.Execute(null);
                }

                e.Handled = true;
            }
            else if (key != Key.Tab
                && key != Key.Left
                && key != Key.Right
                && key != Key.Up
                && key != Key.Down
                && key != Key.Space)
            {
                e.Handled = true;
            }

            return;
        }

        // Escape closes an open panel; otherwise it clears the calculator.
        if (key == Key.Escape && modifiers == ModifierKeys.None && !e.IsRepeat)
        {
            e.Handled = true;
            if (_vm.ActivePanel != AppPanel.None)
            {
                _vm.ClosePanel();
            }
            else
            {
                _vm.ClearAll();
                CalculatorRoot.Flash("ClearAll");
            }

            return;
        }

        // While a panel is open, its own controls handle Tab, arrows, Space and Enter.
        if (_vm.ActivePanel != AppPanel.None)
        {
            return;
        }

        // Clipboard shortcuts (calculator mode only).
        if (modifiers == ModifierKeys.Control)
        {
            if (key == Key.C)
            {
                _vm.CopyResult();
                e.Handled = true;
                return;
            }

            if (key == Key.V)
            {
                _vm.Paste();
                e.Handled = true;
                return;
            }
        }

        if (ctrl || alt)
        {
            return;
        }

        // Let Enter activate a focused title-bar button so keyboard navigation stays usable.
        if (key == Key.Enter && TitleBar.IsKeyboardFocusWithin)
        {
            return;
        }

        Action? action = null;
        string? tag = null;
        bool allowRepeat = false;

        int keyCode = (int)key;
        if (!shift && keyCode >= (int)Key.D0 && keyCode <= (int)Key.D9)
        {
            int digit = keyCode - (int)Key.D0;
            action = () => _vm.InputDigit(digit);
            tag = "Digit" + digit;
            allowRepeat = true;
        }
        else if (keyCode >= (int)Key.NumPad0 && keyCode <= (int)Key.NumPad9)
        {
            int digit = keyCode - (int)Key.NumPad0;
            action = () => _vm.InputDigit(digit);
            tag = "Digit" + digit;
            allowRepeat = true;
        }
        else
        {
            switch (key)
            {
                case Key.D8 when shift:
                    action = () => _vm.ApplyOperator(BinaryOperator.Multiply);
                    tag = "Multiply";
                    break;

                case Key.Decimal:
                case Key.OemPeriod when !shift:
                    action = _vm.InputDecimalPoint;
                    tag = "Decimal";
                    break;

                case Key.Add:
                    action = () => _vm.ApplyOperator(BinaryOperator.Add);
                    tag = "Add";
                    break;

                case Key.OemPlus when shift:
                    action = () => _vm.ApplyOperator(BinaryOperator.Add);
                    tag = "Add";
                    break;

                case Key.OemPlus:
                    action = _vm.Calculate;
                    tag = "Equals";
                    break;

                case Key.Subtract:
                case Key.OemMinus when !shift:
                    action = () => _vm.ApplyOperator(BinaryOperator.Subtract);
                    tag = "Subtract";
                    break;

                case Key.Multiply:
                    action = () => _vm.ApplyOperator(BinaryOperator.Multiply);
                    tag = "Multiply";
                    break;

                case Key.Divide:
                case Key.OemQuestion when !shift:
                    action = () => _vm.ApplyOperator(BinaryOperator.Divide);
                    tag = "Divide";
                    break;

                case Key.Enter:
                    action = _vm.Calculate;
                    tag = "Equals";
                    break;

                case Key.Back:
                    action = _vm.Backspace;
                    tag = "Backspace";
                    allowRepeat = true;
                    break;

                case Key.Delete:
                    action = _vm.ClearEntry;
                    tag = "ClearEntry";
                    break;
            }
        }

        if (action is null)
        {
            return;
        }

        e.Handled = true;

        if (e.IsRepeat && !allowRepeat)
        {
            return;
        }

        action();
        CalculatorRoot.Flash(tag);
    }
}
