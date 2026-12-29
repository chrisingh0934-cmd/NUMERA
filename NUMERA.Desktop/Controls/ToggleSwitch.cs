using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Numera.Desktop.Services;

namespace Numera.Desktop.Controls;

/// <summary>An accessible CheckBox rendered as an animated switch. Thumb position and track fill both show state.</summary>
public sealed class ToggleSwitch : CheckBox
{
    private const double ThumbTravel = 16.0;

    private TranslateTransform? _thumbTranslate;
    private bool _hasThumb;
    private bool _loaded;

    public ToggleSwitch()
    {
        Checked += (_, _) => AnimateThumb();
        Unchecked += (_, _) => AnimateThumb();
        Loaded += (_, _) =>
        {
            _loaded = true;
            SnapThumb();
        };
        Unloaded += (_, _) => _loaded = false;
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _thumbTranslate = GetTemplateChild("ThumbTranslate") as TranslateTransform;
        _hasThumb = false;
        SnapThumb();
    }

    private void AnimateThumb()
    {
        if (_thumbTranslate is null)
        {
            return;
        }

        double target = IsChecked == true ? ThumbTravel : 0.0;
        if (!_loaded || !_hasThumb || !MotionPreferences.IsEnabled)
        {
            SnapThumb();
            return;
        }

        var animation = new DoubleAnimation(target, MotionPreferences.Duration(140))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.HoldEnd
        };
        _thumbTranslate.BeginAnimation(TranslateTransform.XProperty, animation, HandoffBehavior.SnapshotAndReplace);
    }

    private void SnapThumb()
    {
        if (_thumbTranslate is null)
        {
            return;
        }

        _thumbTranslate.BeginAnimation(TranslateTransform.XProperty, null);
        _thumbTranslate.X = IsChecked == true ? ThumbTravel : 0.0;
        _hasThumb = true;
    }
}
