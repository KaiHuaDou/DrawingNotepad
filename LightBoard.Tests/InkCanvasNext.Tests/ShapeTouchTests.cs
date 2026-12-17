using System.Windows;
using System.Windows.Ink;

namespace InkCanvasNext.Tests;

/// <summary>
/// 形状绘制的多指行为：形状只在单指上下文（EvalDraw/Draw）存活；
/// Draw 落第二指在擦除模式外升级 MultiDraw 并按当前预览提交形状，EvalDraw 落第二指捏合缩放优先、仍放弃形状
/// 所有测试体在 STA 线程上执行（WPF 控件与触摸输入管线要求）
/// </summary>
public class ShapeTouchTests
{
    private static readonly Point P1 = new(100, 100);
    private static readonly Point End1 = new(500, 500);        // 第一指的结束点：与 P1 成 45°，Shift 约束不影响结果
    private static readonly Point Stray2 = new(260, 560);      // 附加指位置

    private static Point EndOf(Stroke stroke)
    {
        var points = stroke.StylusPoints;
        return new Point(points[^1].X, points[^1].Y);
    }

    [Fact]
    public void Draw_SecondFinger_ShapeStaysOwnedByFirstPointer( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Line;
            var finger1 = host.Device( );
            var finger2 = host.Device( );

            finger1.Down(host.Target, P1);
            finger1.Move(host.Target, TestPoints.BeyondDisplacement(host, P1)); // EvalDraw -> Draw，形状在途
            finger2.Down(host.Target, TestPoints.CloseTo(host, P1));

            // 附加指没有输出也不触发提交，形状草稿仍由开始草稿的指针驱动
            Assert.True(SessionAssert.Draw(host.Canvas));

            finger2.Move(host.Target, Stray2);
            finger2.Up(host.Target, Stray2);
            Assert.Empty(host.Canvas.Strokes);
            finger1.Move(host.Target, End1);
            finger1.Up(host.Target, End1);

            var stroke = Assert.Single(host.Canvas.Strokes);
            Assert.Equal(P1, stroke.StylusPoints[0].ToPoint( ));
            Assert.Equal(End1, EndOf(stroke));
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void Draw_MoreFingers_ShapeCommitsOnOwnerLift( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Line;
            var finger1 = host.Device( );
            var finger2 = host.Device( );
            var finger3 = host.Device( );

            finger1.Down(host.Target, P1);
            finger1.Move(host.Target, TestPoints.BeyondDisplacement(host, P1));
            finger2.Down(host.Target, TestPoints.CloseTo(host, P1));
            finger3.Down(host.Target, Stray2);
            finger3.Move(host.Target, new Point(320, 300));
            finger1.Move(host.Target, End1);
            finger1.Up(host.Target, End1);

            // 附加指没有输出，所属指抬手按终点提交形状
            var stroke = Assert.Single(host.Canvas.Strokes);
            Assert.Equal(P1, stroke.StylusPoints[0].ToPoint( ));
            Assert.Equal(End1, EndOf(stroke));
        });
    }

    [Fact]
    public void Draw_SecondFinger_CircleCommitsOnOwnerLift( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Circle;
            var finger1 = host.Device( );
            var finger2 = host.Device( );

            finger1.Down(host.Target, P1);
            finger1.Move(host.Target, new Point(200, 100));
            finger2.Down(host.Target, TestPoints.CloseTo(host, P1));
            finger2.Move(host.Target, Stray2);
            finger1.Up(host.Target, new Point(200, 100));
            finger2.Up(host.Target, Stray2);

            // 附加指没有输出，所属指抬手提交唯一的圆形笔画
            var stroke = Assert.Single(host.Canvas.Strokes);
            Assert.Equal(InkCanvasNext.CircleSegments + 1, stroke.StylusPoints.Count);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void Draw_SingleFinger_CommitsAtLiftPoint( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Line;
            var finger = host.Device( );

            finger.Down(host.Target, P1);
            finger.Move(host.Target, TestPoints.BeyondDisplacement(host, P1));
            finger.Up(host.Target, End1);

            var stroke = Assert.Single(host.Canvas.Strokes);
            Assert.Equal(End1, EndOf(stroke));
        });
    }

    [Fact]
    public void EvalDraw_SecondFinger_CancelsShape_EntersPanZoom( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Line;
            host.Device( ).Down(host.Target, P1);
            host.Device( ).Down(host.Target, TestPoints.CloseTo(host, P1));

            // 未移动即落第二指：捏合缩放优先，形状预览放弃
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            Assert.Empty(host.Canvas.Strokes);
        });
    }
}
