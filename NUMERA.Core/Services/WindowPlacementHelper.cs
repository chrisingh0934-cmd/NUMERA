using Numera.Core.Models;

namespace Numera.Core.Services;

/// <summary>A virtual-screen rectangle in device-independent pixels. Right and Bottom are exclusive.</summary>
public readonly record struct MonitorBounds(double Left, double Top, double Width, double Height)
{
    public double Right => Left + Width;

    public double Bottom => Top + Height;
}

/// <summary>Restores a saved window position only when it remains usable on the available monitors.</summary>
public static class WindowPlacementHelper
{
    public const double MinVisibleWidth = 96;
    public const double MinVisibleTitleBarHeight = 32;
    public const double TitleBarHeightForVisibility = 48;

    public static WindowPlacementSettings Restore(WindowPlacementSettings? saved, MonitorBounds virtualScreen)
    {
        bool validMonitor = double.IsFinite(virtualScreen.Left)
            && double.IsFinite(virtualScreen.Top)
            && double.IsFinite(virtualScreen.Width)
            && double.IsFinite(virtualScreen.Height)
            && virtualScreen.Width > 0
            && virtualScreen.Height > 0;

        WindowPlacementSettings source = (saved ?? new WindowPlacementSettings()).Normalize();
        if (!validMonitor)
        {
            return new WindowPlacementSettings
            {
                HasSavedPlacement = false,
                Width = source.Width,
                Height = source.Height,
                IsMaximized = false
            };
        }

        double width = ClampSize(source.Width, WindowMetrics.MinWidth, WindowMetrics.DefaultWidth, virtualScreen.Width);
        double height = ClampSize(source.Height, WindowMetrics.MinHeight, WindowMetrics.DefaultHeight, virtualScreen.Height);
        double left;
        double top;

        bool usableSavedPlacement = source.HasSavedPlacement
            && HasEnoughVisibleArea(source.Left, source.Top, width, height, virtualScreen);

        if (usableSavedPlacement)
        {
            double maxLeft = virtualScreen.Right - width;
            double maxTop = virtualScreen.Bottom - height;
            left = Math.Clamp(source.Left, virtualScreen.Left, maxLeft);
            top = Math.Clamp(source.Top, virtualScreen.Top, maxTop);
        }
        else
        {
            left = virtualScreen.Left + (virtualScreen.Width - width) / 2d;
            top = virtualScreen.Top + (virtualScreen.Height - height) / 2d;
        }

        left = Math.Clamp(left, virtualScreen.Left, Math.Max(virtualScreen.Left, virtualScreen.Right - width));
        top = Math.Clamp(top, virtualScreen.Top, Math.Max(virtualScreen.Top, virtualScreen.Bottom - height));

        return new WindowPlacementSettings
        {
            HasSavedPlacement = true,
            Left = left,
            Top = top,
            Width = width,
            Height = height,
            IsMaximized = source.IsMaximized && usableSavedPlacement
        };
    }

    private static double ClampSize(double requested, double minimum, double fallback, double available)
    {
        double size = double.IsFinite(requested) && requested > 0 ? requested : fallback;
        size = Math.Max(size, minimum);
        return Math.Min(size, available);
    }

    private static bool HasEnoughVisibleArea(double left, double top, double width, double height, MonitorBounds monitor)
    {
        if (!double.IsFinite(left) || !double.IsFinite(top))
        {
            return false;
        }

        double overlapWidth = Math.Min(left + width, monitor.Right) - Math.Max(left, monitor.Left);
        double titleBarHeight = Math.Min(height, TitleBarHeightForVisibility);
        double overlapHeight = Math.Min(top + titleBarHeight, monitor.Bottom) - Math.Max(top, monitor.Top);

        return overlapWidth >= Math.Min(MinVisibleWidth, width)
            && overlapHeight >= Math.Min(MinVisibleTitleBarHeight, titleBarHeight);
    }
}
