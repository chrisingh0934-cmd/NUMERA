using System.Windows;

namespace Numera.Desktop.Services;

/// <summary>Central check for the operating system's reduced-motion preference.</summary>
public static class MotionPreferences
{
    public static bool IsEnabled => SystemParameters.ClientAreaAnimation;

    public static TimeSpan Duration(int milliseconds)
    {
        return IsEnabled ? TimeSpan.FromMilliseconds(milliseconds) : TimeSpan.Zero;
    }
}
