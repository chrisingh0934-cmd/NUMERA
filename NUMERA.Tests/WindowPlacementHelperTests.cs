using Numera.Core.Models;
using Numera.Core.Services;

namespace Numera.Tests;

public class WindowPlacementHelperTests
{
    private static readonly MonitorBounds FullHd = new(0, 0, 1920, 1080);

    [Fact]
    public void Restore_FirstRun_CentersDefaultWindow()
    {
        WindowPlacementSettings result = WindowPlacementHelper.Restore(null, FullHd);

        Assert.True(result.HasSavedPlacement);
        Assert.Equal(WindowMetrics.DefaultWidth, result.Width);
        Assert.Equal(WindowMetrics.DefaultHeight, result.Height);
        Assert.Equal((1920 - WindowMetrics.DefaultWidth) / 2, result.Left, 3);
        Assert.Equal((1080 - WindowMetrics.DefaultHeight) / 2, result.Top, 3);
        Assert.False(result.IsMaximized);
    }

    [Fact]
    public void Restore_ValidSavedPlacement_IsPreserved()
    {
        var saved = new WindowPlacementSettings
        {
            HasSavedPlacement = true,
            Left = 100,
            Top = 80,
            Width = 500,
            Height = 700,
            IsMaximized = true
        };

        WindowPlacementSettings result = WindowPlacementHelper.Restore(saved, FullHd);

        Assert.Equal(100, result.Left);
        Assert.Equal(80, result.Top);
        Assert.Equal(500, result.Width);
        Assert.Equal(700, result.Height);
        Assert.True(result.IsMaximized);
    }

    [Theory]
    [InlineData(50000, 50000)]
    [InlineData(-1000, 100)]
    [InlineData(100, -1000)]
    [InlineData(1920, 1080)]
    public void Restore_OffscreenPlacement_IsCentered(double left, double top)
    {
        var saved = new WindowPlacementSettings
        {
            HasSavedPlacement = true,
            Left = left,
            Top = top,
            Width = 500,
            Height = 700,
            IsMaximized = true
        };

        WindowPlacementSettings result = WindowPlacementHelper.Restore(saved, FullHd);

        Assert.Equal((1920 - 500) / 2.0, result.Left, 3);
        Assert.Equal((1080 - 700) / 2.0, result.Top, 3);
        Assert.False(result.IsMaximized);
    }

    [Fact]
    public void Restore_TooLittleHorizontalOverlap_IsCentered()
    {
        var saved = new WindowPlacementSettings
        {
            HasSavedPlacement = true,
            Left = 1920 - 50,
            Top = 100,
            Width = 500,
            Height = 700
        };

        WindowPlacementSettings result = WindowPlacementHelper.Restore(saved, FullHd);

        Assert.Equal((1920 - 500) / 2.0, result.Left, 3);
        Assert.Equal((1080 - 700) / 2.0, result.Top, 3);
    }

    [Fact]
    public void Restore_PartiallyVisiblePlacement_IsClampedInsideMonitor()
    {
        var saved = new WindowPlacementSettings
        {
            HasSavedPlacement = true,
            Left = 1920 - 150,
            Top = 1080 - 100,
            Width = 500,
            Height = 700
        };

        WindowPlacementSettings result = WindowPlacementHelper.Restore(saved, FullHd);

        Assert.Equal(1920 - 500, result.Left);
        Assert.Equal(1080 - 700, result.Top);
        Assert.Equal(500, result.Width);
        Assert.Equal(700, result.Height);
    }

    [Fact]
    public void Restore_PartiallyOffLeftWithEnoughOverlap_IsClampedToLeftEdge()
    {
        var saved = new WindowPlacementSettings
        {
            HasSavedPlacement = true,
            Left = -300,
            Top = 100,
            Width = 500,
            Height = 700
        };

        WindowPlacementSettings result = WindowPlacementHelper.Restore(saved, FullHd);

        Assert.Equal(0, result.Left);
        Assert.Equal(100, result.Top);
        Assert.Equal(500, result.Width);
    }

    [Fact]
    public void Restore_TooSmallSize_IsRaisedToMinimum()
    {
        var saved = new WindowPlacementSettings
        {
            HasSavedPlacement = true,
            Left = 50,
            Top = 60,
            Width = 10,
            Height = 20
        };

        WindowPlacementSettings result = WindowPlacementHelper.Restore(saved, FullHd);

        Assert.Equal(WindowMetrics.MinWidth, result.Width);
        Assert.Equal(WindowMetrics.MinHeight, result.Height);
        Assert.Equal(50, result.Left);
        Assert.Equal(60, result.Top);
    }

    [Fact]
    public void Restore_SizeLargerThanMonitor_IsClampedToMonitor()
    {
        var saved = new WindowPlacementSettings
        {
            HasSavedPlacement = true,
            Left = 200,
            Top = 200,
            Width = 5000,
            Height = 4000
        };

        WindowPlacementSettings result = WindowPlacementHelper.Restore(saved, FullHd);

        Assert.Equal(1920, result.Width);
        Assert.Equal(1080, result.Height);
        Assert.Equal(0, result.Left);
        Assert.Equal(0, result.Top);
    }

    [Fact]
    public void Restore_SecondaryMonitorWithNegativeCoordinates_UsesThatMonitor()
    {
        var leftMonitor = new MonitorBounds(-1920, 0, 1920, 1080);
        var saved = new WindowPlacementSettings
        {
            HasSavedPlacement = true,
            Left = -1500,
            Top = 100,
            Width = 500,
            Height = 700,
            IsMaximized = true
        };

        WindowPlacementSettings preserved = WindowPlacementHelper.Restore(saved, leftMonitor);
        Assert.Equal(-1500, preserved.Left);
        Assert.Equal(100, preserved.Top);
        Assert.True(preserved.IsMaximized);

        WindowPlacementSettings centered = WindowPlacementHelper.Restore(null, leftMonitor);
        Assert.Equal(-1920 + (1920 - WindowMetrics.DefaultWidth) / 2.0, centered.Left, 3);
        Assert.Equal((1080 - WindowMetrics.DefaultHeight) / 2.0, centered.Top, 3);
    }

    [Fact]
    public void Restore_MonitorSmallerThanMinimumDimensions_ClampsWindowToMonitor()
    {
        var tiny = new MonitorBounds(0, 0, 300, 400);
        var saved = new WindowPlacementSettings
        {
            HasSavedPlacement = true,
            Left = 20,
            Top = 20,
            Width = 404,
            Height = 620
        };

        WindowPlacementSettings result = WindowPlacementHelper.Restore(saved, tiny);

        Assert.Equal(300, result.Width);
        Assert.Equal(400, result.Height);
        Assert.Equal(0, result.Left);
        Assert.Equal(0, result.Top);
    }

    [Fact]
    public void Restore_InvalidMonitor_DoesNotThrow()
    {
        var saved = new WindowPlacementSettings { HasSavedPlacement = true, Left = 10, Top = 10, Width = 500, Height = 700 };

        WindowPlacementSettings result = WindowPlacementHelper.Restore(saved, new MonitorBounds(0, 0, 0, 0));

        Assert.False(result.HasSavedPlacement);
        Assert.Equal(500, result.Width);
        Assert.Equal(700, result.Height);
    }

    [Fact]
    public void Restore_NonFiniteSavedCoordinates_AreTreatedAsFirstRun()
    {
        var saved = new WindowPlacementSettings
        {
            HasSavedPlacement = true,
            Left = double.NaN,
            Top = double.PositiveInfinity,
            Width = double.NaN,
            Height = -20,
            IsMaximized = true
        };

        WindowPlacementSettings result = WindowPlacementHelper.Restore(saved, FullHd);

        Assert.True(result.HasSavedPlacement);
        Assert.Equal(WindowMetrics.DefaultWidth, result.Width);
        Assert.Equal(WindowMetrics.DefaultHeight, result.Height);
        Assert.Equal((1920 - WindowMetrics.DefaultWidth) / 2.0, result.Left, 3);
        Assert.Equal((1080 - WindowMetrics.DefaultHeight) / 2.0, result.Top, 3);
        Assert.False(result.IsMaximized);
    }

    [Fact]
    public void Restore_PlacementWithTitleBarOffTop_IsCentered()
    {
        var saved = new WindowPlacementSettings
        {
            HasSavedPlacement = true,
            Left = 100,
            Top = -30,
            Width = 500,
            Height = 700
        };

        WindowPlacementSettings result = WindowPlacementHelper.Restore(saved, FullHd);

        Assert.Equal((1920 - 500) / 2.0, result.Left, 3);
        Assert.Equal((1080 - 700) / 2.0, result.Top, 3);
    }

    [Fact]
    public void Restore_SlightlyNegativeTop_IsClampedInsideMonitor()
    {
        var saved = new WindowPlacementSettings
        {
            HasSavedPlacement = true,
            Left = 100,
            Top = -10,
            Width = 500,
            Height = 700
        };

        WindowPlacementSettings result = WindowPlacementHelper.Restore(saved, FullHd);

        Assert.Equal(100, result.Left);
        Assert.Equal(0, result.Top);
    }
}
