using System.Windows;

// 对应：LightBoard/InkCanvasNext/MultiTouch.cs
namespace InkCanvasNext.Tests;

/// <summary>
/// 多指笔画在抬手时提交，清空在途视觉后不产生笔画
/// </summary>
public class MultiTouchFrameTests
{
    private static readonly Point P1 = new(400, 300);

    [Fact]
    public void MultiDraw_CommitsOnlyOnUp( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { MultiDrawFromDrawOnly = false });
            var finger1 = host.Device( );
            var finger2 = host.Device( );

            finger1.Down(host.Target, P1);
            finger2.Down(host.Target, TestPoints.FarFrom(host, P1));
            Assert.Equal(TouchState.MultiDraw, host.Canvas.State);

            finger1.Move(host.Target, new Point(410, 300));
            Assert.Empty(host.Canvas.Strokes);

            finger1.Up(host.Target, new Point(410, 300));
            finger2.Up(host.Target, TestPoints.FarFrom(host, P1));

            Assert.Equal(2, host.Canvas.Strokes.Count);
            Assert.Contains(host.Canvas.Strokes, stroke => stroke.StylusPoints.Count >= 2);
        });
    }

    [Fact]
    public void ClearMultiTouchVisuals_DiscardsInflightStrokes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { MultiDrawFromDrawOnly = false });
            var finger1 = host.Device( );
            var finger2 = host.Device( );
            var farPoint = TestPoints.FarFrom(host, P1);

            finger1.Down(host.Target, P1);
            finger2.Down(host.Target, farPoint);
            finger1.Move(host.Target, new Point(410, 300));

            host.Canvas.ClearMultiTouchVisuals( );

            finger1.Move(host.Target, new Point(420, 300));
            finger1.Up(host.Target, new Point(420, 300));
            finger2.Up(host.Target, farPoint);

            Assert.Empty(host.Canvas.Strokes);
        });
    }
}
