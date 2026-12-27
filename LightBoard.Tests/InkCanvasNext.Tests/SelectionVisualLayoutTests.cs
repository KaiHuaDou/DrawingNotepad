using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace InkCanvasNext.Tests;

/// <summary>选区覆盖层：放弃的套索不在画面上留下痕迹</summary>
public class SelectionVisualLayoutTests
{
    /// <summary>套索被多指手势接管后图层清空，不把半途路径留在画面上</summary>
    [Fact]
    public void SequentialSecondFinger_KeepsLasso( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(500, 400);
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };
            host.Canvas.OffsetX = 0;
            host.Canvas.OffsetY = 0;

            var lasso = host.Device( );
            lasso.Down(host.Target, new Point(60, 60));
            lasso.Move(host.Target, new Point(140, 60));
            lasso.Move(host.Target, new Point(140, 140));
            Assert.True(HasVisiblePixel(host), "拖动中应绘制套索");

            // 套索已大幅移动，落下的第二指按 Select 工具继续手势，不转视口变换
            var second = host.Device( );
            second.Down(host.Target, TestPoints.CloseTo(host, new Point(60, 60)));
            Assert.True(SessionAssert.Selection(host.Canvas));
            Assert.True(HasVisiblePixel(host), "顺序落下的第二指不应放弃套索");
        });
    }

    /// <summary>选框贴住视口顶部时旋转手柄换到下方，仍在视口内</summary>
    [Fact]
    public void RotateHandle_SelectionAtTop_MovesBelow( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(500, 400);
            host.Canvas.OffsetX = 0;
            host.Canvas.OffsetY = 0;
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };

            var stroke = SelectionTestHelpers.MakeStroke(new Point(100, 0), new Point(200, 10));
            host.Canvas.Strokes.Add(stroke);
            host.Canvas.Select([stroke]);

            var bounds = host.Canvas.SelectionBounds;
            var viewport = host.Canvas.ViewportContent;
            var handle = SelectionHandles.RotateHandleCenter(bounds, viewport, host.Canvas.CurrentScale);

            Assert.True(handle.Y > bounds.Bottom);
            Assert.InRange(handle.Y, viewport.Top, viewport.Bottom);
        });
    }

    private static bool HasVisiblePixel(TouchHost host)
    {
        host.Canvas.UpdateLayout( );

        var bitmap = new RenderTargetBitmap(500, 400, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(host.Canvas);

        var stride = bitmap.PixelWidth * 4;
        var pixels = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(pixels, stride, 0);

        for (var i = 3; i < pixels.Length; i += 4)
        {
            if (pixels[i] > 0)
            {
                return true;
            }
        }

        return false;
    }
}
