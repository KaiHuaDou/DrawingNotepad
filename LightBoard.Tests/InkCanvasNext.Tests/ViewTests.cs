using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace InkCanvasNext.Tests;

/// <summary>
/// 视图模型：视口与内容坐标的互换、锚定缩放、平移、限制，
/// 以及它与载体（LayoutTransform + TranslateTransform）实际映射的一致性
/// </summary>
public class ViewTests
{
    [Theory]
    [InlineData(1.0, 0, 0, 100, 200, 100, 200)]
    [InlineData(2.0, 300, 1000, 100, 200, -100, -600)]
    [InlineData(0.5, 100, 50, 1000, 2000, 400, 950)]
    [InlineData(10.0, 5000, 20000, 700, 1600, 2000, -4000)]
    public void ToViewport_AppliesScaleThenOffset(
        double scale, double offsetX, double offsetY,
        double contentX, double contentY,
        double expectedX, double expectedY)
    {
        var view = new View(scale, offsetX, offsetY);

        var actual = view.ToViewport(new Point(contentX, contentY));

        Assert.Equal(expectedX, actual.X, 12);
        Assert.Equal(expectedY, actual.Y, 12);
    }

    [Theory]
    [InlineData(1.0, 0, 0)]
    [InlineData(2.0, 300, 1000)]
    [InlineData(0.5, 100, 50)]
    [InlineData(0.1, 0, 0)]
    [InlineData(10.0, 5000, 20000)]
    public void ToContent_IsInverseOfToViewport(double scale, double offsetX, double offsetY)
    {
        var view = new View(scale, offsetX, offsetY);

        var point = new Point(1234.5, 6789.25);

        Assert.Equal(point.X, view.ToContent(view.ToViewport(point)).X, 9);
        Assert.Equal(point.Y, view.ToContent(view.ToViewport(point)).Y, 9);
    }

    [Theory]
    [InlineData(1.0, 0, 0, 300, 400, 2.5)]
    [InlineData(2.0, 300, 1000, 640, 360, 0.5)]
    [InlineData(0.5, 100, 50, 10, 20, 10.0)]
    [InlineData(10.0, 5000, 20000, 1200, 700, 0.1)]
    public void ZoomAt_KeepsAnchorContentPointInPlace(
        double scale, double offsetX, double offsetY,
        double anchorX, double anchorY, double targetScale)
    {
        var view = new View(scale, offsetX, offsetY);
        var anchor = new Point(anchorX, anchorY);
        var content = view.ToContent(anchor);

        var zoomed = view.ZoomAt(anchor, targetScale);

        Assert.Equal(targetScale, zoomed.Scale, 12);
        Assert.Equal(anchor.X, zoomed.ToViewport(content).X, 9);
        Assert.Equal(anchor.Y, zoomed.ToViewport(content).Y, 9);
    }

    [Theory]
    [InlineData(1.0, 0, 0, 120, -80)]
    [InlineData(2.0, 300, 1000, -45, 60)]
    [InlineData(0.5, 100, 50, 0, 0)]
    [InlineData(10.0, 5000, 20000, 33.5, 7.25)]
    public void Pan_MovesContentOppositeToOffsetDelta(double scale, double offsetX, double offsetY, double dx, double dy)
    {
        var view = new View(scale, offsetX, offsetY);
        var content = new Point(500, 750);

        var before = view.ToViewport(content);
        var after = view.Pan(new Vector(dx, dy)).ToViewport(content);

        Assert.Equal(before.X - dx, after.X, 9);
        Assert.Equal(before.Y - dy, after.Y, 9);
    }

    [Theory]
    [InlineData(1.0, -100, -200, 0, 0, 0, 0)]
    [InlineData(1.0, 500, 500, 300, 400, 300, 400)]
    [InlineData(2.0, double.MaxValue, double.MaxValue, 14080, 33760, 14080, 33760)]
    [InlineData(1.0, 100, 100, -50, -50, 0, 0)]
    public void Clamp_BoundsOffsetsToZeroAndLimit(
        double scale, double offsetX, double offsetY,
        double maxOffsetX, double maxOffsetY,
        double expectedX, double expectedY)
    {
        var actual = new View(scale, offsetX, offsetY).Clamp(maxOffsetX, maxOffsetY);

        Assert.Equal(scale, actual.Scale, 12);
        Assert.Equal(expectedX, actual.OffsetX, 12);
        Assert.Equal(expectedY, actual.OffsetY, 12);
    }

    [Fact]
    public void Clamp_ContentAndViewport_ClampsScaleAndOffsets( )
    {
        var actual = new View(20, 5000, -100)
            .Clamp(new Size(1000, 500), new Size(400, 300), 0.1, 4);

        Assert.Equal(4, actual.Scale, 12);
        Assert.Equal(3600, actual.OffsetX, 12);
        Assert.Equal(0, actual.OffsetY, 12);
    }

    [Fact]
    public void Clamp_EmptyViewport_OnlyClampsScale( )
    {
        var actual = new View(20, 123, 456)
            .Clamp(new Size(1000, 500), Size.Empty, 0.1, 4);

        Assert.Equal(4, actual.Scale, 12);
        Assert.Equal(123, actual.OffsetX, 12);
        Assert.Equal(456, actual.OffsetY, 12);
    }

    [Theory]
    [InlineData(0.1)]
    [InlineData(10.0)]
    public void ZoomAt_AtExtremeScale_ProducesFiniteOffsets(double scale)
    {
        var view = new View(1.0, 1000, 2000);

        var actual = view
            .ZoomAt(new Point(1280, 800), scale)
            .Pan(new Vector(double.MaxValue / 4, -double.MaxValue / 4))
            .Clamp(double.MaxValue, double.MaxValue);

        Assert.True(double.IsFinite(actual.OffsetX));
        Assert.True(double.IsFinite(actual.OffsetY));
        Assert.Equal(scale, actual.Scale, 12);
    }

    /// <summary>
    /// 模型必须与宿主的真实映射一致：LayoutTransform 负责缩放、TranslateTransform 负责平移，
    /// offset 因此以视口 DIP 计
    /// </summary>
    [Theory]
    [InlineData(1.0, 0, 0)]
    [InlineData(2.0, 300, 1000)]
    [InlineData(0.5, 100, 200)]
    public void ToViewport_MatchesHostMapping(double scale, double offsetX, double offsetY)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.CurrentScale = scale;
            host.Canvas.OffsetX = offsetX;
            host.Canvas.OffsetY = offsetY;
            host.Canvas.UpdateLayout( );

            var view = new View(host.Canvas.CurrentScale, host.Canvas.OffsetX, host.Canvas.OffsetY);
            var content = new Point(1000, 2000);

            var expected = view.ToViewport(content);
            var actual = host.Target.TranslatePoint(content, host.Canvas);

            Assert.Equal(expected.X, actual.X, 6);
            Assert.Equal(expected.Y, actual.Y, 6);
        });
    }

    /// <summary>内容整体平移后按同量抬高偏移，内容在屏幕上的位置不变</summary>
    [Theory]
    [InlineData(1.0, 100, 200, 40, -30)]
    [InlineData(2.0, 300, 1000, -10, 25)]
    [InlineData(0.5, 100, 50, 33, 7)]
    public void Shifted_KeepsContentOnScreen(double scale, double offsetX, double offsetY, double dx, double dy)
    {
        var view = new View(scale, offsetX, offsetY);
        var content = new Point(500, 750);

        var before = view.ToViewport(content);
        var after = view.Shifted(new Vector(dx, dy)).ToViewport(new Point(content.X + dx, content.Y + dy));

        Assert.Equal(before.X, after.X, 9);
        Assert.Equal(before.Y, after.Y, 9);
    }

    /// <summary>视口在内容坐标中的矩形与视角换算一致；空视口返回空矩形</summary>
    [Fact]
    public void ContentRect_MapsViewportCornersToContent( )
    {
        var view = new View(2.0, 300, 1000);
        var viewport = new Size(1280, 800);

        var rect = view.ContentRect(viewport);

        Assert.Equal(view.ToContent(new Point(0, 0)).X, rect.Left, 9);
        Assert.Equal(view.ToContent(new Point(0, 0)).Y, rect.Top, 9);
        Assert.Equal(view.ToContent(new Point(viewport.Width, viewport.Height)).X, rect.Right, 9);
        Assert.Equal(view.ToContent(new Point(viewport.Width, viewport.Height)).Y, rect.Bottom, 9);

        Assert.True(view.ContentRect(Size.Empty).IsEmpty);
    }

    /// <summary>视口尺寸取自控件自身，画布比视口大时只显示视口内内容</summary>
    [Fact]
    public void Viewport_ClipsOversizedContent( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(500, 400);
            host.Canvas.OffsetX = 0;
            host.Canvas.OffsetY = 0;

            host.Canvas.Strokes.Add(new Stroke(
                [new StylusPoint(100, 100), new StylusPoint(1000, 100)],
                new DrawingAttributes { Color = Colors.Black, Width = 12, Height = 12, FitToCurve = false }));
            host.Canvas.UpdateLayout( );

            Assert.Equal(host.Canvas.ActualWidth, host.Canvas.ViewportSize.Width, 6);
            Assert.Equal(host.Canvas.ActualHeight, host.Canvas.ViewportSize.Height, 6);

            var bitmap = new RenderTargetBitmap(1200, 400, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(host.Canvas);

            Assert.True(ContainsInk(bitmap, 150, 100), "视口内内容应可见");
            Assert.False(ContainsInk(bitmap, 700, 100), "视口外内容应被裁剪");
        });
    }

    private static bool ContainsInk(RenderTargetBitmap bitmap, int x, int y)
    {
        var pixel = new byte[4];
        bitmap.CopyPixels(new Int32Rect(x, y, 1, 1), pixel, 4, 0);

        return pixel[3] > 0;
    }
}
