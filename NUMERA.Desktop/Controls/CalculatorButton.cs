using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Numera.Desktop.Services;

namespace Numera.Desktop.Controls;

/// <summary>
/// A button with short hover/press transitions, a press scale, a keyboard flash and a visible focus ring.
/// All animation durations collapse to zero when the operating system disables client-area animations.
/// </summary>
public class CalculatorButton : Button
{
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(CalculatorButton),
            new FrameworkPropertyMetadata(new CornerRadius(12)));

    public static readonly DependencyProperty FocusRingBrushProperty =
        DependencyProperty.Register(
            nameof(FocusRingBrush),
            typeof(Brush),
            typeof(CalculatorButton),
            new FrameworkPropertyMetadata(Brushes.Transparent));

    private Border? _root;
    private ScaleTransform? _scale;
    private UIElement? _hoverOverlay;
    private UIElement? _pressOverlay;
    private bool _isHovered;
    private bool _isPressed;

    public CalculatorButton()
    {
        MouseEnter += OnMouseEntered;
        MouseLeave += OnMouseLeft;
        PreviewMouseLeftButtonDown += OnPreviewMouseDown;
        PreviewMouseLeftButtonUp += OnPreviewMouseUp;
        LostMouseCapture += OnLostMouseCapture;
        Loaded += (_, _) => SnapVisuals();
        IsEnabledChanged += (_, _) =>
        {
            if (!IsEnabled)
            {
                _isHovered = false;
                _isPressed = false;
            }

            SnapVisuals();
        };
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public Brush FocusRingBrush
    {
        get => (Brush)GetValue(FocusRingBrushProperty);
        set => SetValue(FocusRingBrushProperty, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _root = GetTemplateChild("Root") as Border;
        _scale = _root?.RenderTransform as ScaleTransform ?? GetTemplateChild("ScaleTransform") as ScaleTransform;
        _hoverOverlay = GetTemplateChild("HoverOverlay") as UIElement;
        _pressOverlay = GetTemplateChild("PressOverlay") as UIElement;
        SnapVisuals();
    }

    /// <summary>Briefly plays the pressed visual. Used when a physical key activates the matching calculator button.</summary>
    public void Flash()
    {
        if (!IsEnabled || !MotionPreferences.IsEnabled)
        {
            return;
        }

        if (_pressOverlay is not null)
        {
            var overlay = new DoubleAnimationUsingKeyFrames
            {
                Duration = TimeSpan.FromMilliseconds(165),
                FillBehavior = FillBehavior.Stop
            };
            overlay.KeyFrames.Add(new LinearDoubleKeyFrame(0.95, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(28))));
            overlay.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(160))));
            _pressOverlay.BeginAnimation(OpacityProperty, overlay, HandoffBehavior.SnapshotAndReplace);
        }

        if (_scale is not null)
        {
            double baseScale = BaseScale;
            var scaleX = CreateFlashScaleAnimation(baseScale);
            var scaleY = CreateFlashScaleAnimation(baseScale);
            _scale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX, HandoffBehavior.SnapshotAndReplace);
            _scale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY, HandoffBehavior.SnapshotAndReplace);
        }
    }

    private static DoubleAnimationUsingKeyFrames CreateFlashScaleAnimation(double baseScale)
    {
        var animation = new DoubleAnimationUsingKeyFrames
        {
            Duration = TimeSpan.FromMilliseconds(175),
            FillBehavior = FillBehavior.Stop
        };
        var downEase = new CubicEase { EasingMode = EasingMode.EaseOut };
        var upEase = new CubicEase { EasingMode = EasingMode.EaseOut };
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(0.955, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(32)), downEase));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(baseScale, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(170)), upEase));
        return animation;
    }

    private double BaseScale => _isPressed ? 0.955 : _isHovered ? 1.012 : 1.0;

    private void OnMouseEntered(object sender, System.Windows.Input.MouseEventArgs e)
    {
        _isHovered = true;
        AnimateVisuals(animate: true);
    }

    private void OnMouseLeft(object sender, System.Windows.Input.MouseEventArgs e)
    {
        _isHovered = false;
        AnimateVisuals(animate: true);
    }

    private void OnPreviewMouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        _isPressed = true;
        AnimateVisuals(animate: true);
    }

    private void OnPreviewMouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _isPressed = false;
        AnimateVisuals(animate: true);
    }

    private void OnLostMouseCapture(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_isPressed)
        {
            _isPressed = false;
            AnimateVisuals(animate: true);
        }
    }

    private void AnimateVisuals(bool animate)
    {
        if (_root is null)
        {
            return;
        }

        bool useAnimation = animate && MotionPreferences.IsEnabled;
        AnimateOverlay(_hoverOverlay, _isHovered && !_isPressed ? 1.0 : 0.0, 120, useAnimation);
        AnimateOverlay(_pressOverlay, _isPressed ? 1.0 : 0.0, 90, useAnimation);

        if (_scale is not null)
        {
            double target = BaseScale;
            AnimateScale(ScaleTransform.ScaleXProperty, target, _isPressed ? 90 : 130, useAnimation);
            AnimateScale(ScaleTransform.ScaleYProperty, target, _isPressed ? 90 : 130, useAnimation);
        }
    }

    private void SnapVisuals()
    {
        if (_root is null)
        {
            return;
        }

        SnapOverlay(_hoverOverlay, _isHovered && !_isPressed ? 1.0 : 0.0);
        SnapOverlay(_pressOverlay, _isPressed ? 1.0 : 0.0);

        if (_scale is not null)
        {
            double target = BaseScale;
            _scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            _scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            _scale.ScaleX = target;
            _scale.ScaleY = target;
        }
    }

    private static void AnimateOverlay(UIElement? element, double target, int milliseconds, bool useAnimation)
    {
        if (element is null)
        {
            return;
        }

        if (!useAnimation)
        {
            SnapOverlay(element, target);
            return;
        }

        var animation = new DoubleAnimation(target, MotionPreferences.Duration(milliseconds))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.HoldEnd
        };
        element.BeginAnimation(OpacityProperty, animation, HandoffBehavior.SnapshotAndReplace);
    }

    private static void SnapOverlay(UIElement? element, double value)
    {
        if (element is null)
        {
            return;
        }

        element.BeginAnimation(OpacityProperty, null);
        element.Opacity = value;
    }

    private void AnimateScale(DependencyProperty property, double target, int milliseconds, bool useAnimation)
    {
        if (_scale is null)
        {
            return;
        }

        if (!useAnimation)
        {
            _scale.BeginAnimation(property, null);
            _scale.SetValue(property, target);
            return;
        }

        var animation = new DoubleAnimation(target, MotionPreferences.Duration(milliseconds))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.HoldEnd
        };
        _scale.BeginAnimation(property, animation, HandoffBehavior.SnapshotAndReplace);
    }
}
