using System.Windows.Controls;

namespace Numera.Desktop.Views;

public partial class ConfirmationDialogView : UserControl
{
    public ConfirmationDialogView()
    {
        InitializeComponent();
    }

    public bool IsCancelButtonFocused => ConfirmCancelButton.IsKeyboardFocused;

    public void FocusCancelButton()
    {
        ConfirmCancelButton.Focus();
    }
}
