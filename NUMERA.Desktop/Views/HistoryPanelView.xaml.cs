using System.Windows.Controls;

namespace Numera.Desktop.Views;

public partial class HistoryPanelView : UserControl
{
    public HistoryPanelView()
    {
        InitializeComponent();
    }

    public void FocusCloseButton()
    {
        CloseButton.Focus();
    }
}
