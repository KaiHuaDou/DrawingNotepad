namespace InkCanvasNext.Tests;

/// <summary>构造期选项的收拢与派生</summary>
public class OptionsTests
{
    [Fact]
    public void TouchSpacingThreshold_Custom_Kept( )
    {
        var options = new InkCanvasNextOptions { TouchSpacingThreshold = 500 };

        Assert.Equal(500, options.TouchSpacingThreshold, 6);
    }

    [Fact]
    public void TouchSpacingThreshold_Invalid_DerivesFromWorkArea( )
    {
        var options = new InkCanvasNextOptions { TouchSpacingThreshold = -1 };

        Assert.Equal(new InkCanvasNextOptions( ).TouchSpacingThreshold, options.TouchSpacingThreshold, 6);
    }

    [Fact]
    public void Defaults_ProvideExpectedValues( )
    {
        var options = new InkCanvasNextOptions( );

        Assert.True(options.SmoothZoom);
        Assert.Equal(InkCanvasNextOptions.SmoothLagDefault, options.SmoothLag);
        Assert.True(options.MultiDrawFromDrawOnly);
        Assert.True(options.ShapeDrawFocus);
        Assert.True(options.ShapeDrawCenter);
        Assert.True(options.ShapeDrawAsymptote);
        Assert.True(options.ShapeDrawCylinderBaseCenter);
        Assert.True(options.ShapeDrawConeBaseCenter);
        Assert.True(options.ShapeCylinderDashed);
        Assert.True(options.ShapeConeDashed);
        Assert.True(options.ShapeCubeDashed);

        var pen = options.Pen;
        Assert.True(pen.UseDevicePressure);
        Assert.True(pen.HoverCursor);
        Assert.True(pen.BarrelErase);

        Assert.Equal(150, options.PalmMinWidth);
        Assert.Equal(100, options.PalmMinHeight);
    }

    [Fact]
    public void SmoothLag_OutOfRange_ClampedToBounds( )
    {
        Assert.Equal(InkCanvasNextOptions.SmoothLagMin, new InkCanvasNextOptions { SmoothLag = -1 }.SmoothLag);
        Assert.Equal(InkCanvasNextOptions.SmoothLagMax, new InkCanvasNextOptions { SmoothLag = 2 }.SmoothLag);
        Assert.Equal(InkCanvasNextOptions.SmoothLagDefault, new InkCanvasNextOptions { SmoothLag = double.NaN }.SmoothLag);
    }

    [Fact]
    public void PalmThresholds_KeepLongSideNotBelowShortSide( )
    {
        var options = new InkCanvasNextOptions
        {
            PalmMinWidth = 240,
            PalmMinHeight = 300
        };

        Assert.True(options.PalmMinWidth >= options.PalmMinHeight);
    }

    [Fact]
    public void LaserLifetime_OutOfRange_Clamps( )
    {
        Assert.Equal(InkCanvasNextOptions.LaserLifetimeMin, new InkCanvasNextOptions { LaserLifetime = 0.1 }.LaserLifetime);
        Assert.Equal(InkCanvasNextOptions.LaserLifetimeMax, new InkCanvasNextOptions { LaserLifetime = 100 }.LaserLifetime);
        Assert.Equal(InkCanvasNextOptions.LaserLifetimeDefault, new InkCanvasNextOptions { LaserLifetime = double.NaN }.LaserLifetime);
    }

    [Fact]
    public void LaserLifetime_DefaultsToThreeSeconds( )
    {
        Assert.Equal(3, new InkCanvasNextOptions( ).LaserLifetime);
    }

    [Fact]
    public void SimultaneousTouchGroupDistance_Invalid_DerivesFromWorkArea( )
    {
        var options = new InkCanvasNextOptions { SimultaneousTouchGroupDistance = -1 };

        Assert.Equal(new InkCanvasNextOptions( ).SimultaneousTouchGroupDistance, options.SimultaneousTouchGroupDistance, 6);
    }

    [Fact]
    public void SimultaneousTouchGroupIgnorePositionMaxFingers_OutOfRange_Clamps( )
    {
        Assert.Equal(
            InkCanvasNextOptions.SimultaneousTouchGroupIgnorePositionMaxFingersMin,
            new InkCanvasNextOptions { SimultaneousTouchGroupIgnorePositionMaxFingers = 0 }.SimultaneousTouchGroupIgnorePositionMaxFingers);
        Assert.Equal(
            InkCanvasNextOptions.SimultaneousTouchGroupIgnorePositionMaxFingersMax,
            new InkCanvasNextOptions { SimultaneousTouchGroupIgnorePositionMaxFingers = 4 }.SimultaneousTouchGroupIgnorePositionMaxFingers);
    }
}
