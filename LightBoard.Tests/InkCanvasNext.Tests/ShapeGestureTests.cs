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

            Assert.Equal(TouchState.Idle, host.Canvas.State);
            Assert.Single(host.Canvas.Strokes);
        });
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
    public void ShapeLine_SecondFinger_TakesOverGesture_NoStroke( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Line;

            var a = host.Device( );
            a.Down(host.Target, P1);
            host.Device( ).Down(host.Target, TestPoints.CloseTo(host, P1));
            Assert.Equal(TouchState.PanZoom, host.Canvas.State);

            a.Up(host.Target, P1);
            Assert.Empty(host.Canvas.Strokes);
        });
    }
}
