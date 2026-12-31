using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;

namespace InkCanvasNext.Tests;

/// <summary>内层墨迹宿主（InkPresenter）的输入表面与笔画集合同步</summary>
public class InkHostTests
{
    [Fact]
    public void BlankArea_HitTest_HitsInkSurface( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            var result = VisualTreeHelper.HitTest(host.Canvas.InkHost, new Point(10, 10));

            Assert.NotNull(result);
        });
    }

    [Fact]
    public void StrokesReplaced_UpdatesInkHostStrokes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var strokes = new StrokeCollection( );

            host.Canvas.Strokes = strokes;

            Assert.Same(strokes, host.Canvas.InkHost.Strokes);
        });
    }
}
