using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Numera.Desktop.Views;

public partial class SettingsPanelView : UserControl
{
    public SettingsPanelView()
    {
        InitializeComponent();
    }

    public void FocusCloseButton()
    {
        CloseButton.Focus();
    }

    /// <summary>
    /// A closed ComboBox normally changes its selection when the mouse wheel passes over it.
    /// Forward the wheel to the settings scroller instead so scrolling never changes a preference.
    /// </summary>
    private void OnSettingComboBoxPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not ComboBox comboBox || comboBox.IsDropDownOpen)
        {
            return;
        }

        e.Handled = true;
        if (VisualTreeHelper.GetParent(comboBox) is UIElement parent)
        {
            parent.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
            {
                RoutedEvent = MouseWheelEvent,
                Source = comboBox
            });
        }
    }
}
