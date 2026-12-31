using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

using static InkCanvasNext.Tests.SelectionTestHelpers;

// 对应：LightBoard/InkCanvasNext/Shapes.cs
namespace InkCanvasNext.Tests;

/// <summary>形状模式下的单指与多指路由</summary>
public class ShapeGestureTests
{
    /// <summary>全部形状种类：新增枚举值未实现几何时该用例失败</summary>
    public static TheoryData<ShapeKind> Shapes
    {
        get
        {
            var data = new TheoryData<ShapeKind>( );
            foreach (var shape in Enum.GetValues<ShapeKind>( ))
            {
                data.Add(shape);
            }

            return data;
        }
    }

    // 形状模式

    [Theory]
    [MemberData(nameof(Shapes))]
    public void Shape_SingleFinger_CommitsStroke(ShapeKind kind)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = kind;

            var finger = host.Device( );
            finger.Down(host.Target, P1);
            finger.Move(host.Target, TestPoints.BeyondDisplacement(host, P1));
            finger.Up(host.Target, TestPoints.BeyondDisplacement(host, P1));

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.NotEmpty(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void ShapeDashedLine_SingleFinger_CommitsDashSegmentsEndingAtPointer( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.DashedLine;
            const double dash = InkCanvasNext.ShapeDashLength;
            const double period = dash + InkCanvasNext.ShapeDashGap;
            var start = new Point(100, 200);
            var end = new Point(start.X + 2 * period + dash * 0.5, start.Y);

            var finger = host.Device( );
            finger.Down(host.Target, start);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Equal(3, host.Canvas.Strokes.Count);
            for (var i = 0; i < host.Canvas.Strokes.Count; i++)
            {
                var stroke = host.Canvas.Strokes[i];
                Assert.False(stroke.DrawingAttributes.FitToCurve);
                Assert.Equal(2, stroke.StylusPoints.Count);
                var s0 = stroke.StylusPoints[0].ToPoint( );
                var s1 = stroke.StylusPoints[1].ToPoint( );
                Assert.Equal(start.Y, s0.Y, 6);
                Assert.Equal(start.Y, s1.Y, 6);
                Assert.Equal(start.X + i * period, s0.X, 6);
                Assert.Equal(i < 2 ? start.X + i * period + dash : end.X, s1.X, 6);
            }
        });
    }

    [Fact]
    public void ShapeDashedLine_Undo_RemovesAllSegmentsAtOnce( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.DashedLine;
            var start = new Point(100, 200);
            var end = new Point(start.X + 10 * (InkCanvasNext.ShapeDashLength + InkCanvasNext.ShapeDashGap), start.Y);

            var finger = host.Device( );
            finger.Down(host.Target, start);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.True(host.Canvas.Strokes.Count > 1);

            host.Canvas.Undo( );

            Assert.Empty(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void ShapeCoordinateSystem_SingleFinger_CommitsAxesAndUndoAll( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.CoordinateSystem;
            var start = new Point(200, 200);
            var end = new Point(280, 160);

            var finger = host.Device( );
            finger.Down(host.Target, start);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            Assert.Equal(4, host.Canvas.Strokes.Count);
            AssertAxisStroke(host.Canvas.Strokes[0], new Point(120, 200), new Point(280, 200));
            AssertAxisStroke(host.Canvas.Strokes[1], new Point(200, 240), new Point(200, 160));
            Assert.Equal(3, host.Canvas.Strokes[2].StylusPoints.Count);
            Assert.Equal(new Point(280, 200), host.Canvas.Strokes[2].StylusPoints[1].ToPoint( ));
            Assert.Equal(3, host.Canvas.Strokes[3].StylusPoints.Count);
            Assert.Equal(new Point(200, 160), host.Canvas.Strokes[3].StylusPoints[1].ToPoint( ));

            host.Canvas.Undo( );
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void ShapeEllipse_SingleFinger_CommitsClosedEllipseWithSemiAxes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Ellipse;
            var center = new Point(200, 200);
            var end = new Point(300, 250);

            var finger = host.Device( );
            finger.Down(host.Target, center);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            Assert.Equal(3, host.Canvas.Strokes.Count);
            var stroke = host.Canvas.Strokes[0];
            const int count = InkCanvasNext.CircleSegments + 1;
            Assert.Equal(count, stroke.StylusPoints.Count);
            foreach (var stylusPoint in stroke.StylusPoints)
            {
                var p = stylusPoint.ToPoint( );
                var nx = (p.X - center.X) / 100;
                var ny = (p.Y - center.Y) / 50;
                Assert.Equal(1, nx * nx + ny * ny, 6);
            }

            Assert.Equal(center.X, stroke.StylusPoints[InkCanvasNext.CircleSegments / 4].X, 6);
            Assert.Equal(center.Y + 50, stroke.StylusPoints[InkCanvasNext.CircleSegments / 4].Y, 6);

            var focus = Math.Sqrt(100 * 100 - 50 * 50);
            AssertFocus(host.Canvas.Strokes[1], new Point(center.X + focus, center.Y));
            AssertFocus(host.Canvas.Strokes[2], new Point(center.X - focus, center.Y));
        });
    }

    [Fact]
    public void ShapeHyperbola_SingleFinger_CommitsMirroredBranchesAndUndoAll( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Hyperbola;
            // 两支按 HyperbolaMaxParameter 延伸，起点需远离画布左上边界以免触发画布扩展平移内容
            var center = new Point(600, 500);
            var end = new Point(640, 560);

            var finger = host.Device( );
            finger.Down(host.Target, center);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            Assert.Equal(4, host.Canvas.Strokes.Count);
            var right = host.Canvas.Strokes[0].StylusPoints;
            var left = host.Canvas.Strokes[1].StylusPoints;
            Assert.Equal(InkCanvasNext.CircleSegments + 1, right.Count);
            Assert.Equal(InkCanvasNext.CircleSegments + 1, left.Count);

            const int vertexIndex = InkCanvasNext.CircleSegments / 2;
            Assert.Equal(new Point(640, 500), right[vertexIndex].ToPoint( ));
            Assert.Equal(new Point(560, 500), left[vertexIndex].ToPoint( ));
            for (var i = 0; i < right.Count; i++)
            {
                Assert.Equal(right[i].X - center.X, center.X - left[i].X, 6);
                Assert.Equal(right[i].Y, left[i].Y, 6);
            }

            var focus = Math.Sqrt(40 * 40 + 60 * 60);
            AssertFocus(host.Canvas.Strokes[2], new Point(center.X + focus, center.Y));
            AssertFocus(host.Canvas.Strokes[3], new Point(center.X - focus, center.Y));

            host.Canvas.Undo( );
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void ShapeEllipse_FocusDisabled_CommitsCurveOnly( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new InkCanvasNextOptions { ShapeDrawFocus = false });
            host.Shape = ShapeKind.Ellipse;
            var center = new Point(200, 200);
            var end = new Point(300, 250);

            var finger = host.Device( );
            finger.Down(host.Target, center);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            Assert.Single(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void ShapeHyperbola_FocusDisabled_CommitsBranchesOnly( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new InkCanvasNextOptions { ShapeDrawFocus = false });
            host.Shape = ShapeKind.Hyperbola;
            var center = new Point(600, 500);
            var end = new Point(640, 560);

            var finger = host.Device( );
            finger.Down(host.Target, center);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            Assert.Equal(2, host.Canvas.Strokes.Count);
        });
    }

    private static void AssertFocus(Stroke stroke, Point focus)
    {
        var point = Assert.Single(stroke.StylusPoints);
        Assert.Equal(focus, point.ToPoint( ));
    }

    private static void AssertAxisStroke(Stroke stroke, Point start, Point end)
    {
        Assert.Equal(2, stroke.StylusPoints.Count);
        Assert.Equal(start, stroke.StylusPoints[0].ToPoint( ));
        Assert.Equal(end, stroke.StylusPoints[1].ToPoint( ));
    }

    [Fact]
    public void ShapeRectangle_SingleFinger_CommitsCornersInOrder( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Rectangle;
            var start = new Point(100, 100);
            var end = new Point(300, 220);

            var finger = host.Device( );
            finger.Down(host.Target, start);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            var stroke = Assert.Single(host.Canvas.Strokes);
            Assert.Equal(5, stroke.StylusPoints.Count);
            Assert.Equal(start, stroke.StylusPoints[0].ToPoint( ));
            Assert.Equal(new Point(end.X, start.Y), stroke.StylusPoints[1].ToPoint( ));
            Assert.Equal(end, stroke.StylusPoints[2].ToPoint( ));
            Assert.Equal(new Point(start.X, end.Y), stroke.StylusPoints[3].ToPoint( ));
            Assert.Equal(start, stroke.StylusPoints[4].ToPoint( ));
        });
    }

    [Fact]
    public void ShapeArrow_SingleFinger_RetracesHead( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Arrow;
            var start = new Point(100, 100);
            var end = new Point(300, 100);

            var finger = host.Device( );
            finger.Down(host.Target, start);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            var stroke = Assert.Single(host.Canvas.Strokes);
            Assert.Equal(5, stroke.StylusPoints.Count);
            Assert.Equal(start, stroke.StylusPoints[0].ToPoint( ));
            Assert.Equal(end, stroke.StylusPoints[1].ToPoint( ));
            Assert.Equal(end, stroke.StylusPoints[3].ToPoint( ));
        });
    }

    [Fact]
    public void ShapeLine_SecondFinger_StartsSecondShape_NoView( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Line;

            var a = host.Device( );
            var b = host.Device( );
            var secondPoint = TestPoints.CloseTo(host, P1);
            a.Down(host.Target, P1);
            b.Down(host.Target, secondPoint);
            Assert.False(SessionAssert.ViewTransform(host.Canvas));
            Assert.Equal(2, host.Canvas.CaptureDebugSnapshot( ).Sessions.Length);

            a.Up(host.Target, P1);
            b.Up(host.Target, secondPoint);
            Assert.Empty(host.Canvas.Strokes);
        });
    }
}
