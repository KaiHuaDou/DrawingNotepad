using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace InkCanvasNext.Tests;

/// <summary>选区覆盖层：放弃的套索不在画面上留下痕迹</summary>
public class SelectionVisualLayoutTests
{
    /// <summary>套索被多指手势接管后图层清空，不把半途路径留在画面上</summary>
    [Fact]
    public void AbandonedLasso_LeavesNoTrail( )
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

            // 第二指并入把套索交给双指缩放：本次路径放弃，图层清空
            var second = host.Device( );
            second.Down(host.Target, TestPoints.CloseTo(host, new Point(60, 60)));
            Assert.Equal(TouchState.PanZoom, host.Canvas.State);
            Assert.False(HasVisiblePixel(host), "放弃的套索不应留在画面上");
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
