using System.Windows;
using System.Windows.Ink;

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

            Assert.Equal(6, host.Canvas.Strokes.Count);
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

            var reachX = 40 * Math.Cosh(InkCanvasNext.HyperbolaMaxParameter);
            var reachY = 60 * Math.Cosh(InkCanvasNext.HyperbolaMaxParameter);
            var rising = host.Canvas.Strokes[4].StylusPoints;
            Assert.Equal(2, rising.Count);
            Assert.Equal(new Point(center.X - reachX, center.Y - reachY), rising[0].ToPoint( ));
            Assert.Equal(new Point(center.X + reachX, center.Y + reachY), rising[1].ToPoint( ));
            var falling = host.Canvas.Strokes[5].StylusPoints;
            Assert.Equal(2, falling.Count);
            Assert.Equal(new Point(center.X - reachX, center.Y + reachY), falling[0].ToPoint( ));
            Assert.Equal(new Point(center.X + reachX, center.Y - reachY), falling[1].ToPoint( ));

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
            using var host = new TouchHost(options: new InkCanvasNextOptions
            {
                ShapeDrawFocus = false,
                ShapeDrawAsymptote = false
            });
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

    [Fact]
    public void ShapeCone_SingleFinger_CommitsOutlineDashPiecesAndBaseCenter( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Cone;
            var apex = new Point(200, 120);
            var end = new Point(300, 260);

            var finger = host.Device( );
            finger.Down(host.Target, apex);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            var strokes = host.Canvas.Strokes;
            Assert.True(strokes.Count > 3);
            var rx = Math.Abs(end.X - apex.X);
            var ry = rx * InkCanvasNext.SolidRimRatio;
            var outline = strokes[0];
            Assert.Equal(InkCanvasNext.CircleSegments / 2 + 3, outline.StylusPoints.Count);
            Assert.Equal(apex, outline.StylusPoints[0].ToPoint( ));
            Assert.Equal(end, outline.StylusPoints[1].ToPoint( ));
            for (var i = 1; i < strokes.Count - 1; i++)
            {
                Assert.True(strokes[i].StylusPoints.Count >= 2);
                foreach (var stylusPoint in strokes[i].StylusPoints)
                {
                    var p = stylusPoint.ToPoint( );
                    var nx = (p.X - apex.X) / rx;
                    var ny = (p.Y - end.Y) / ry;
                    Assert.Equal(1, nx * nx + ny * ny, 2);
                    Assert.True(p.Y <= end.Y + 1e-9);
                }
            }

            var center = strokes[^1];
            Assert.Equal(new Point(apex.X, end.Y), Assert.Single(center.StylusPoints).ToPoint( ));
        });
    }

    [Fact]
    public void ShapeCone_SolidHidden_CommitsOutlineAndBaseCenterOnly( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new InkCanvasNextOptions
            {
                ShapeConeDashed = false,
                ShapeDrawConeBaseCenter = false
            });
            host.Shape = ShapeKind.Cone;
            var apex = new Point(200, 120);
            var end = new Point(300, 260);

            var finger = host.Device( );
            finger.Down(host.Target, apex);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            var stroke = Assert.Single(host.Canvas.Strokes);
            Assert.Equal(InkCanvasNext.CircleSegments / 2 + 3, stroke.StylusPoints.Count);
            Assert.Equal(apex, stroke.StylusPoints[0].ToPoint( ));
            Assert.Equal(end, stroke.StylusPoints[1].ToPoint( ));
        });
    }

    [Fact]
    public void ShapeCylinder_SingleFinger_CommitsTopSideDashPiecesAndBaseCenter( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Cylinder;
            var topCenter = new Point(200, 120);
            var end = new Point(300, 260);

            var finger = host.Device( );
            finger.Down(host.Target, topCenter);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            var strokes = host.Canvas.Strokes;
            Assert.True(strokes.Count > 4);
            var rx = Math.Abs(end.X - topCenter.X);
            var ry = rx * InkCanvasNext.SolidRimRatio;

            var top = strokes[0].StylusPoints;
            Assert.Equal(InkCanvasNext.CircleSegments + 1, top.Count);
            foreach (var stylusPoint in top)
            {
                var p = stylusPoint.ToPoint( );
                var nx = (p.X - topCenter.X) / rx;
                var ny = (p.Y - topCenter.Y) / ry;
                Assert.Equal(1, nx * nx + ny * ny, 6);
            }

            var side = strokes[1].StylusPoints;
            Assert.Equal(InkCanvasNext.CircleSegments / 2 + 3, side.Count);
            Assert.Equal(new Point(topCenter.X - rx, topCenter.Y), side[0].ToPoint( ));
            Assert.Equal(new Point(topCenter.X - rx, end.Y), side[1].ToPoint( ));
            Assert.Equal(new Point(topCenter.X + rx, end.Y), side[^2].ToPoint( ));
            Assert.Equal(new Point(topCenter.X + rx, topCenter.Y), side[^1].ToPoint( ));
            for (var i = 2; i < strokes.Count - 1; i++)
            {
                Assert.True(strokes[i].StylusPoints.Count >= 2);
                foreach (var stylusPoint in strokes[i].StylusPoints)
                {
                    var p = stylusPoint.ToPoint( );
                    var nx = (p.X - topCenter.X) / rx;
                    var ny = (p.Y - end.Y) / ry;
                    Assert.Equal(1, nx * nx + ny * ny, 2);
                    Assert.True(p.Y <= end.Y + 1e-9);
                }
            }

            var center = strokes[^1];
            Assert.Equal(new Point(topCenter.X, end.Y), Assert.Single(center.StylusPoints).ToPoint( ));
        });
    }

    [Fact]
    public void ShapeCylinder_SolidHidden_CommitsTopAndSideOnly( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new InkCanvasNextOptions
            {
                ShapeCylinderDashed = false,
                ShapeDrawCylinderBaseCenter = false
            });
            host.Shape = ShapeKind.Cylinder;
            var topCenter = new Point(200, 120);
            var end = new Point(300, 260);

            var finger = host.Device( );
            finger.Down(host.Target, topCenter);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            Assert.Equal(2, host.Canvas.Strokes.Count);
            Assert.Equal(InkCanvasNext.CircleSegments + 1, host.Canvas.Strokes[0].StylusPoints.Count);
            Assert.Equal(InkCanvasNext.CircleSegments / 2 + 3, host.Canvas.Strokes[1].StylusPoints.Count);
            var side = host.Canvas.Strokes[1].StylusPoints;
            Assert.Equal(new Point(100, 260), side[1].ToPoint( ));
            Assert.Equal(new Point(300, 260), side[^2].ToPoint( ));
        });
    }

    [Fact]
    public void ShapeCube_SingleFinger_CommitsFacesAndConnectorsWithUndoAll( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new InkCanvasNextOptions { ShapeCubeDashed = false });
            host.Shape = ShapeKind.Cube;
            var start = new Point(100, 100);
            var end = new Point(310, 220);

            var finger = host.Device( );
            finger.Down(host.Target, start);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            var depth = Math.Min(end.X - start.X, end.Y - start.Y) * InkCanvasNext.CubeDepthRatio;
            var frontTopLeft = new Point(start.X, start.Y);
            var frontTopRight = new Point(end.X, start.Y);
            var frontBottomRight = new Point(end.X, end.Y);
            var frontBottomLeft = new Point(start.X, end.Y);
            var backTopLeft = new Point(start.X + depth, start.Y - depth);
            var backTopRight = new Point(end.X + depth, start.Y - depth);
            var backBottomRight = new Point(end.X + depth, end.Y - depth);

            Assert.Equal(5, host.Canvas.Strokes.Count);
            AssertCorners(host.Canvas.Strokes[0], [frontTopLeft, frontTopRight, frontBottomRight, frontBottomLeft, frontTopLeft]);
            AssertCorners(host.Canvas.Strokes[1], [backTopLeft, backTopRight, backBottomRight]);
            AssertCorners(host.Canvas.Strokes[2], [frontTopLeft, backTopLeft]);
            AssertCorners(host.Canvas.Strokes[3], [frontTopRight, backTopRight]);
            AssertCorners(host.Canvas.Strokes[4], [frontBottomRight, backBottomRight]);

            host.Canvas.Undo( );
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void ShapeCircle_SingleFinger_CommitsCircleAndCenterMark( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Circle;
            var center = new Point(200, 200);
            var end = new Point(300, 200);

            var finger = host.Device( );
            finger.Down(host.Target, center);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            Assert.Equal(2, host.Canvas.Strokes.Count);
            var circle = host.Canvas.Strokes[0].StylusPoints;
            Assert.Equal(InkCanvasNext.CircleSegments + 1, circle.Count);
            foreach (var stylusPoint in circle)
            {
                var p = stylusPoint.ToPoint( );
                var dx = p.X - center.X;
                var dy = p.Y - center.Y;
                Assert.Equal(100 * 100, dx * dx + dy * dy, 4);
            }

            Assert.Equal(center, Assert.Single(host.Canvas.Strokes[1].StylusPoints).ToPoint( ));
        });
    }

    [Fact]
    public void ShapeHyperbola_AsymptoteDisabled_CommitsBranchesAndFocusesOnly( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new InkCanvasNextOptions { ShapeDrawAsymptote = false });
            host.Shape = ShapeKind.Hyperbola;
            var center = new Point(600, 500);
            var end = new Point(640, 560);

            var finger = host.Device( );
            finger.Down(host.Target, center);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            Assert.Equal(4, host.Canvas.Strokes.Count);
        });
    }

    [Fact]
    public void Shape_MarkOptionsDisabled_CommitsGeometryOnly( )
    {
        StaTest.Run(( ) =>
        {
            var options = new InkCanvasNextOptions
            {
                ShapeDrawFocus = false,
                ShapeDrawCenter = false,
                ShapeDrawAsymptote = false,
                ShapeDrawCylinderBaseCenter = false,
                ShapeDrawConeBaseCenter = false,
                ShapeCylinderDashed = false,
                ShapeConeDashed = false,
                ShapeCubeDashed = false
            };
            using var host = new TouchHost(options: options);
            var finger = host.Device( );
            var strokes = host.Canvas.Strokes;

            Draw(finger, host, ShapeKind.Circle, new Point(200, 200), new Point(300, 200));
            Assert.Single(strokes);
            Draw(finger, host, ShapeKind.Cone, new Point(200, 120), new Point(300, 260));
            Assert.Equal(2, strokes.Count);
            Draw(finger, host, ShapeKind.Cylinder, new Point(200, 620), new Point(300, 760));
            Assert.Equal(4, strokes.Count);
            Draw(finger, host, ShapeKind.Cube, new Point(500, 100), new Point(710, 220));
            Assert.Equal(9, strokes.Count);
            Draw(finger, host, ShapeKind.Hyperbola, new Point(600, 500), new Point(640, 560));
            Assert.Equal(11, strokes.Count);
            Draw(finger, host, ShapeKind.Parabola, new Point(600, 500), new Point(700, 500));
            Assert.Equal(12, strokes.Count);
        });
    }

    [Fact]
    public void ShapeCube_Dashed_CommitsHiddenEdgesAsDashPieces( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Cube;
            var start = new Point(100, 100);
            var end = new Point(310, 220);

            var finger = host.Device( );
            finger.Down(host.Target, start);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            var strokes = host.Canvas.Strokes;
            Assert.True(strokes.Count > 5);
            var depth = Math.Min(end.X - start.X, end.Y - start.Y) * InkCanvasNext.CubeDepthRatio;
            var backTopLeft = new Point(start.X + depth, start.Y - depth);
            var backBottomLeft = new Point(start.X + depth, end.Y - depth);
            var backBottomRight = new Point(end.X + depth, end.Y - depth);
            var frontBottomLeft = new Point(start.X, end.Y);
            Assert.Equal(5, strokes[0].StylusPoints.Count);
            Assert.Equal(3, strokes[1].StylusPoints.Count);
            for (var i = 2; i < 5; i++)
            {
                Assert.Equal(2, strokes[i].StylusPoints.Count);
            }

            for (var i = 5; i < strokes.Count; i++)
            {
                Assert.True(strokes[i].StylusPoints.Count >= 2);
                foreach (var stylusPoint in strokes[i].StylusPoints)
                {
                    var p = stylusPoint.ToPoint( );
                    Assert.True(OnSegment(backTopLeft, backBottomLeft, p)
                        || OnSegment(backBottomLeft, backBottomRight, p)
                        || OnSegment(frontBottomLeft, backBottomLeft, p), $"{p}");
                }
            }

            host.Canvas.Undo( );
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void ShapeParabola_SingleFinger_CommitsCurveAndFocus( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Parabola;
            var vertex = new Point(600, 500);
            var focus = new Point(700, 500);

            var finger = host.Device( );
            finger.Down(host.Target, vertex);
            finger.Move(host.Target, focus);
            finger.Up(host.Target, focus);

            Assert.Equal(2, host.Canvas.Strokes.Count);
            var curve = host.Canvas.Strokes[0].StylusPoints;
            Assert.Equal(InkCanvasNext.CircleSegments + 1, curve.Count);
            const double p = 100;
            for (var i = 0; i < curve.Count; i++)
            {
                var t = -InkCanvasNext.ParabolaMaxParameter
                    + 2 * InkCanvasNext.ParabolaMaxParameter * i / InkCanvasNext.CircleSegments;
                Assert.Equal(new Point(600 + p * t * t, 500 + 2 * p * t), curve[i].ToPoint( ));
            }

            Assert.Equal(focus, Assert.Single(host.Canvas.Strokes[1].StylusPoints).ToPoint( ));
        });
    }

    [Fact]
    public void ShapeRay_SingleFinger_CommitsScreenLengthThroughEnd( )
    {
        StaTest.Run(( ) =>
        {
            // 长度取小于画布对角线的值，避免提交后触发画布扩展平移内容
            const double length = 300;
            using var host = new TouchHost(options: new InkCanvasNextOptions { LineScreenLength = length });
            host.Shape = ShapeKind.Ray;
            var start = new Point(200, 400);
            var end = new Point(300, 300);

            var finger = host.Device( );
            finger.Down(host.Target, start);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            var stroke = Assert.Single(host.Canvas.Strokes);
            Assert.Equal(2, stroke.StylusPoints.Count);
            Assert.Equal(start, stroke.StylusPoints[0].ToPoint( ));
            var dx = end.X - start.X;
            var dy = end.Y - start.Y;
            var d = Math.Sqrt(dx * dx + dy * dy);
            var reach = Math.Max(d, length);
            Assert.Equal(
                new Point(start.X + dx / d * reach, start.Y + dy / d * reach),
                stroke.StylusPoints[1].ToPoint( ));
        });
    }

    [Fact]
    public void ShapeLine_SingleFinger_CommitsScreenLengthCenteredOnMidpoint( )
    {
        StaTest.Run(( ) =>
        {
            // 长度取小于画布对角线的值，避免提交后触发画布扩展平移内容
            const double length = 300;
            using var host = new TouchHost(options: new InkCanvasNextOptions { LineScreenLength = length });
            host.Shape = ShapeKind.Line;
            var start = new Point(300, 300);
            var end = new Point(500, 400);

            var finger = host.Device( );
            finger.Down(host.Target, start);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            var stroke = Assert.Single(host.Canvas.Strokes);
            Assert.Equal(2, stroke.StylusPoints.Count);
            var dx = end.X - start.X;
            var dy = end.Y - start.Y;
            var d = Math.Sqrt(dx * dx + dy * dy);
            var mid = new Point((start.X + end.X) / 2, (start.Y + end.Y) / 2);
            var reach = Math.Max(d, length) / 2;
            Assert.Equal(
                new Point(mid.X - dx / d * reach, mid.Y - dy / d * reach),
                stroke.StylusPoints[0].ToPoint( ));
            Assert.Equal(
                new Point(mid.X + dx / d * reach, mid.Y + dy / d * reach),
                stroke.StylusPoints[1].ToPoint( ));
        });
    }

    private static bool OnSegment(Point a, Point b, Point p)
    {
        const double epsilon = 1e-6;
        var cross = Math.Abs((b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X));
        return cross < epsilon
            && Math.Min(a.X, b.X) - epsilon <= p.X && p.X <= Math.Max(a.X, b.X) + epsilon
            && Math.Min(a.Y, b.Y) - epsilon <= p.Y && p.Y <= Math.Max(a.Y, b.Y) + epsilon;
    }

    private static void Draw(MockTouchDevice finger, TouchHost host, ShapeKind kind, Point start, Point end)
    {
        host.Shape = kind;
        finger.Down(host.Target, start);
        finger.Move(host.Target, end);
        finger.Up(host.Target, end);
    }

    private static void AssertCorners(Stroke stroke, Point[] expected)
    {
        Assert.Equal(expected.Length, stroke.StylusPoints.Count);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i], stroke.StylusPoints[i].ToPoint( ));
        }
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
    public void ShapeSegment_SecondFinger_StartsSecondShape_NoView( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Segment;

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
