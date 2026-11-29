using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace InkCanvasNext.Tests;

/// <summary>设备压力反解：WPF 宽度倍率 1.5p' + 0.25 反算成设备压力</summary>
public class DevicePressureTests
{
    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(0.25f, 0f)]
    [InlineData(0.5f, 1f / 6f)]
    [InlineData(1f, 0.5f)]
    public void Map_UseDevicePressure(float pressure, float expected)
    {
        Assert.Equal(expected, DevicePressureStylusPlugIn.Map(pressure, true), 5);
    }

    [Fact]
    public void Map_FixedPressure( )
    {
        Assert.Equal(0.5f, DevicePressureStylusPlugIn.Map(0f, false));
        Assert.Equal(0.5f, DevicePressureStylusPlugIn.Map(0.5f, false));
        Assert.Equal(0.5f, DevicePressureStylusPlugIn.Map(1f, false));
    }

    [Fact]
    public void Map_ClampsToRange( )
    {
        Assert.Equal(0f, DevicePressureStylusPlugIn.Map(-1f, true));
        Assert.Equal(1f, DevicePressureStylusPlugIn.Map(2f, true));
    }

    /// <summary>设备压力越大，笔画线宽越宽</summary>
    [Fact]
    public void Pressure_DifferentDevicePressure_ProducesDifferentStrokeWidth( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(500, 400);
            host.Canvas.OffsetX = 0;
            host.Canvas.OffsetY = 0;

            var light = DevicePressureStylusPlugIn.Map(0.3f, true);
            var heavy = DevicePressureStylusPlugIn.Map(1f, true);

            host.Canvas.Strokes.Add(Line(light, 60));
            host.Canvas.Strokes.Add(Line(heavy, 180));
            host.Canvas.UpdateLayout( );

            var bitmap = new RenderTargetBitmap(500, 400, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(host.Canvas);

            Assert.True(InkThickness(bitmap, 250, 30, 100) < InkThickness(bitmap, 250, 140, 230));
        });
    }

    private static Stroke Line(float pressure, double y)
    {
        return new Stroke(
            [new StylusPoint(100, y, pressure), new StylusPoint(400, y, pressure)],
            new DrawingAttributes
            {
                Color = Colors.Black,
                Width = 24,
                Height = 24,
                FitToCurve = false
            });
    }

    private static int InkThickness(RenderTargetBitmap bitmap, int x, int top, int bottom)
    {
        var pixel = new byte[4];
        var count = 0;

        for (var y = top; y < bottom; y++)
        {
            bitmap.CopyPixels(new Int32Rect(x, y, 1, 1), pixel, 4, 0);
            if (pixel[3] > 0)
            {
                count++;
            }
        }

        return count;
    }
}
