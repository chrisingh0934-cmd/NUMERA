using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Numera.Desktop.Controls;

namespace Numera.Desktop.Views;

public partial class CalculatorView : UserControl
{
    private readonly Dictionary<string, CalculatorButton> _buttonsByTag = new(StringComparer.Ordinal);

    public CalculatorView()
    {
        InitializeComponent();
        Loaded += (_, _) => CacheButtons();
    }

    /// <summary>Plays the pressed feedback on the keypad button that matches a physical key.</summary>
    public void Flash(string? tag)
    {
        if (string.IsNullOrEmpty(tag))
        {
            return;
        }

        CacheButtons();
        if (_buttonsByTag.TryGetValue(tag, out CalculatorButton? button))
        {
            button.Flash();
        }
    }

    private void CacheButtons()
    {
        if (_buttonsByTag.Count > 0)
        {
            return;
        }

        CollectButtons(this);
    }

    private void CollectButtons(DependencyObject parent)
    {
        int count = VisualTreeHelper.GetChildrenCount(parent);
        for (int i = 0; i < count; i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);
            if (child is CalculatorButton button && button.Tag is string tag && tag.Length > 0)
            {
                _buttonsByTag[tag] = button;
            }

            CollectButtons(child);
        }
    }
}
