using System.Windows;
using System.Windows.Ink;

namespace InkCanvasNext.Tests;

/// <summary>
/// 形状绘制的多指行为：每根手指持有独立会话与草稿，各自移动并在抬手时提交
/// 所有测试体在 STA 线程上执行（WPF 控件与触摸输入管线要求）
/// </summary>
public class ShapeTouchTests
{
    private static readonly Point P1 = new(100, 100);
    private static readonly Point End1 = new(500, 500);
    private static readonly Point Stray2 = new(260, 560);

    private static Point EndOf(Stroke stroke)
    {
        var points = stroke.StylusPoints;
        return new Point(points[^1].X, points[^1].Y);
    }

    [Fact]
    public void Draw_SecondFinger_CreatesSecondShape( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Segment;
            var finger1 = host.Device( );
            var finger2 = host.Device( );

            finger1.Down(host.Target, P1);
            finger1.Move(host.Target, TestPoints.BeyondDisplacement(host, P1));
            var secondStart = TestPoints.CloseTo(host, P1);
            finger2.Down(host.Target, secondStart);
            finger2.Move(host.Target, Stray2);
            finger2.Up(host.Target, Stray2);

            var second = Assert.Single(host.Canvas.Strokes);
            Assert.Equal(secondStart, second.StylusPoints[0].ToPoint( ));
            Assert.Equal(Stray2, EndOf(second));

            finger1.Move(host.Target, End1);
            finger1.Up(host.Target, End1);

            Assert.Equal(2, host.Canvas.Strokes.Count);
            Assert.Contains(host.Canvas.Strokes, stroke => EndOf(stroke) == End1);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void Draw_ThreeFingers_CommitThreeShapes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Segment;
            var starts = new[]
            {
                P1,
                new Point(P1.X + 300, P1.Y),
                new Point(P1.X, P1.Y + 300)
            };
            var ends = new[]
            {
                new Point(P1.X + 80, P1.Y + 20),
                new Point(P1.X + 380, P1.Y + 40),
                new Point(P1.X + 60, P1.Y + 380)
            };
            var devices = starts.Select(_ => host.Device( )).ToArray( );

            for (var i = 0; i < devices.Length; i++)
            {
                devices[i].Down(host.Target, starts[i]);
                devices[i].Move(host.Target, ends[i]);
            }

            for (var i = 0; i < devices.Length; i++)
            {
                devices[i].Up(host.Target, ends[i]);
            }

            Assert.Equal(starts.Length, host.Canvas.Strokes.Count);
            for (var i = 0; i < starts.Length; i++)
            {
                Assert.Contains(host.Canvas.Strokes, stroke => EndOf(stroke) == ends[i]);
            }

            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void Draw_SecondFinger_CircleCommitsTwoShapes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new InkCanvasNextOptions { ShapeDrawCenter = false });
            host.Shape = ShapeKind.Circle;
            var finger1 = host.Device( );
            var finger2 = host.Device( );

            finger1.Down(host.Target, P1);
            finger1.Move(host.Target, new Point(200, 100));
            finger2.Down(host.Target, TestPoints.CloseTo(host, P1));
            finger2.Move(host.Target, Stray2);
            finger1.Up(host.Target, new Point(200, 100));
            finger2.Up(host.Target, Stray2);

            Assert.Equal(2, host.Canvas.Strokes.Count);
            Assert.All(host.Canvas.Strokes, stroke =>
                Assert.Equal(InkCanvasNext.CircleSegments + 1, stroke.StylusPoints.Count));
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void Draw_SingleFinger_CommitsAtLiftPoint( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Segment;
            var finger = host.Device( );

            finger.Down(host.Target, P1);
            finger.Move(host.Target, TestPoints.BeyondDisplacement(host, P1));
            finger.Up(host.Target, End1);

            var stroke = Assert.Single(host.Canvas.Strokes);
            Assert.Equal(End1, EndOf(stroke));
        });
    }

    [Fact]
    public void EvalDraw_SecondFinger_StartsSecondShape_NoPanZoom( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Segment;
            var first = host.Device( );
            var second = host.Device( );
            first.Down(host.Target, P1);
            second.Down(host.Target, TestPoints.CloseTo(host, P1));

            Assert.False(SessionAssert.ViewTransform(host.Canvas));
            Assert.Equal(2, host.Canvas.CaptureDebugSnapshot( ).Sessions.Length);
            Assert.Empty(host.Canvas.Strokes);
            first.Up(host.Target, P1);
            second.Up(host.Target, P1);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }
}
