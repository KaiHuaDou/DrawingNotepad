using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

using static InkCanvasNext.Tests.SelectionTestHelpers;

// 对应：LightBoard/InkCanvasNext/Eraser.Session.cs
namespace InkCanvasNext.Tests;

/// <summary>擦除模式下的手势路由：面积擦、笔画擦与掌擦</summary>
public class EraserGestureTests
{
    // 橡皮模式

    /// <summary>面积擦落指即擦除：单击不移动也擦掉橡皮圈内的笔画，抬手结算为一步撤销</summary>
    [Fact]
    public void EraseAreaMode_TapErasesStroke( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };

            var radius = host.Canvas.EraserDiameter / 2;
            var original = MakeStroke(new Point(P1.X - radius * 0.6, P1.Y), new Point(P1.X + radius * 0.6, P1.Y));
            host.Canvas.Strokes.Add(original);

            var finger = host.Device( );
            finger.Down(host.Target, P1);
            Assert.True(SessionAssert.Pending(host.Canvas));
            Assert.Empty(host.Canvas.Strokes);

            finger.Up(host.Target, P1);
            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.False(host.Canvas.Eraser.FeedbackVisible);

            host.Canvas.Undo( );
            Assert.Same(original, Assert.Single(host.Canvas.Strokes));
        });
    }

    /// <summary>面积擦拖动：落指处与笔画相距一个橡皮直径，按下不擦，橡皮圈移到笔画上才擦除</summary>
    [Fact]
    public void EraseAreaMode_SingleFinger_DragErasesStroke( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };

            var radius = host.Canvas.EraserDiameter / 2;
            var drawPoint = new Point(P1.X + host.Canvas.EraserDiameter, P1.Y);
            host.Canvas.Strokes.Add(MakeStroke(
                new Point(drawPoint.X - radius * 0.6, P1.Y),
                new Point(drawPoint.X + radius * 0.6, P1.Y)));

            var finger = host.Device( );
            finger.Down(host.Target, P1);
            Assert.True(SessionAssert.Pending(host.Canvas));
            Assert.Single(host.Canvas.Strokes);

            finger.Move(host.Target, drawPoint);
            Assert.True(SessionAssert.Draw(host.Canvas));
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    /// <summary>面积擦单指（EvalDraw）落第二指（并拢）：与普通模式同款迁入 PanZoom</summary>
    [Fact]
    public void EraseAreaMode_TwoCloseFingers_EntersPanZoom( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };

            host.Device( ).Down(host.Target, P1);
            host.Device( ).Down(host.Target, TestPoints.CloseTo(host, P1));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
        });
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public void EraseAreaMode_CloseFingers_EntersPan(int fingers)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };
            var points = TestPoints.CloseCluster(host, P1, fingers);
            foreach (var point in points)
            {
                host.Device( ).Down(host.Target, point);
            }

            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            Assert.False(host.Canvas.EraserActive);
        });
    }

    /// <summary>面积擦单指（EvalDraw）落第二指（张开）：不迁多指画笔，保持单指擦除上下文</summary>
    [Fact]
    public void EraseAreaMode_TwoFarFingers_StaysEvalDraw( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };

            var farPoint = TestPoints.FarFrom(host, P1);
            var first = host.Device( );
            var second = host.Device( );
            first.Down(host.Target, P1);
            second.Down(host.Target, farPoint);
            var session = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.True(session.Position.IsToolErase);
            Assert.Equal(2, session.Fingers);
            Assert.Equal(SessionPhase.Pending, session.Position.Phase);
            Assert.Empty(host.Canvas.Strokes);

            second.Up(host.Target, farPoint);
            Assert.Equal(1, Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions).Fingers);
        });
    }

    /// <summary>面积擦 5 指并拢：落满掌擦触点数后转入掌擦</summary>
    [Fact]
    public void EraseAreaMode_FiveCloseFingers_EntersEraser( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };

            var cluster = TestPoints.CloseCluster(host, P1, 5);
            foreach (var point in cluster)
            {
                host.Device( ).Down(host.Target, point);
            }

            Assert.True(SessionAssert.PalmErase(host.Canvas));
        });
    }

    /// <summary>构造期选项写入画布：面积擦直径与掌擦外扩按设置取值</summary>
    [Fact]
    public void EraserOptions_SetAtConstruction_ApplyToCanvas( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { Eraser = new( ) { Diameter = 80, PalmExtra = 20 } });
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };
            var step = TestPoints.Spacing(host) + 1;

            Assert.Equal(80, host.Canvas.EraserDiameter);
            Assert.Equal(20, host.Canvas.options.Eraser.PalmExtra);

            for (var i = 0; i < 5; i++)
            {
                host.Device( ).Down(host.Target, new Point(P1.X + i * step, P1.Y));
            }

            Assert.True(SessionAssert.PalmErase(host.Canvas));
            var expected = Math.Clamp(step * 4 + 20, EraserParameters.DiameterMin, EraserParameters.DiameterMax);
            Assert.Equal(expected, host.Canvas.Eraser.Diameter, 9);
        });
    }

    [Theory]
    [InlineData(600, 400, 300)]
    [InlineData(1200, 700, 600)]
    public void EraseAreaMode_Diameter_CapsAtHalfViewportHeight(double height, double configured, double expected)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(1280, height, new( ) { Eraser = new( ) { Diameter = configured } });
            host.Mode = InkCanvasNextMode.EraseArea;
            var finger = host.Device( );
            finger.Down(host.Target, P1);

            var session = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.True(session.Position.IsToolErase);
            Assert.Equal(expected, session.Eraser!.Value.Diameter, 3);
        });
    }

    [Fact]
    public void EraseAreaMode_MultiFingerEnvelope_CapsAtHalfViewportHeight( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(1280, 600);
            host.Mode = InkCanvasNextMode.EraseArea;
            var step = TestPoints.Spacing(host) + 1;
            for (var i = 0; i < 5; i++)
            {
                host.Device( ).Down(host.Target, new Point(P1.X + i * step, P1.Y));
            }

            Assert.True(SessionAssert.PalmErase(host.Canvas));
            Assert.Equal(300, host.Canvas.Eraser.Diameter, 3);
        });
    }

    /// <summary>面积擦 5 指张开：仍迁入掌擦（普通模式此处迁入 MultiDraw 起笔画）</summary>
    [Fact]
    public void EraseAreaMode_FiveSpreadFingers_EntersEraser( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };

            var step = TestPoints.Spacing(host) + 1; // 相邻间距超过 l，两两最大距离必大于 l
            for (var i = 0; i < 5; i++)
            {
                host.Device( ).Down(host.Target, new Point(P1.X + i * step, P1.Y));
            }

            Assert.True(SessionAssert.PalmErase(host.Canvas));
            var expected = Math.Clamp(
                4 * step + host.Canvas.options.Eraser.PalmExtra,
                EraserParameters.DiameterMin,
                EraserParameters.DiameterMax);
            Assert.Equal(expected, host.Canvas.Eraser.Diameter, 9);
        });
    }

    /// <summary>面积擦 4 指张开 + 掌擦触点数四：擦除工具不看间距，直接迁入掌擦</summary>
    [Fact]
    public void EraseAreaMode_FourSpreadFingers_PalmFingersFour_EntersEraser( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { PalmEraseFingers = 4 });
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };

            var step = TestPoints.Spacing(host) + 1;
            for (var i = 0; i < 4; i++)
            {
                host.Device( ).Down(host.Target, new Point(P1.X + i * step, P1.Y));
            }

            Assert.True(SessionAssert.PalmErase(host.Canvas));
        });
    }

    /// <summary>笔画擦 5 指张开：同样迁入掌擦而非多指画笔</summary>
    [Fact]
    public void EraseStrokeMode_FiveSpreadFingers_EntersEraser( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseStroke };

            var step = TestPoints.Spacing(host) + 1;
            for (var i = 0; i < 5; i++)
            {
                host.Device( ).Down(host.Target, new Point(P1.X + i * step, P1.Y));
            }

            Assert.True(SessionAssert.PalmErase(host.Canvas));
        });
    }

    /// <summary>擦除模式单指确认（Draw）后落第二指：拒绝迁入多指画笔，保持原地擦除上下文；
    /// 附加指抬起后仍保持 Draw，首指抬起才回 Idle</summary>
    [Theory]
    [InlineData(InkCanvasNextMode.EraseArea)]
    [InlineData(InkCanvasNextMode.EraseStroke)]
    public void EraseMode_SecondFingerOnDraw_StaysDraw(InkCanvasNextMode mode)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = mode };

            var startPoint = new Point(165, 100);
            var drawPoint = TestPoints.BeyondDisplacement(host, startPoint);
            var secondPoint = TestPoints.CloseTo(host, startPoint);

            var finger = host.Device( );
            finger.Down(host.Target, startPoint);
            finger.Move(host.Target, drawPoint); // 超过单指位移阈值，EvalDraw -> Draw
            Assert.True(SessionAssert.Draw(host.Canvas));

            var second = host.Device( );
            second.Down(host.Target, secondPoint);
            Assert.True(SessionAssert.Draw(host.Canvas));

            second.Up(host.Target, secondPoint);
            Assert.True(SessionAssert.Draw(host.Canvas));

            finger.Up(host.Target, drawPoint);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    /// <summary>擦除模式单指确认（Draw）后落满掌擦触点数：Draw 不迁掌擦，保持原地擦除上下文</summary>
    [Theory]
    [InlineData(InkCanvasNextMode.EraseArea)]
    [InlineData(InkCanvasNextMode.EraseStroke)]
    public void EraseMode_PalmFingersOnDraw_StaysDraw(InkCanvasNextMode mode)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = mode };

            var startPoint = new Point(165, 100);
            var drawPoint = TestPoints.BeyondDisplacement(host, startPoint);
            var cluster = TestPoints.CloseCluster(host, startPoint, 5);

            var finger = host.Device( );
            finger.Down(host.Target, cluster[0]);
            finger.Move(host.Target, drawPoint); // 超过单指位移阈值，EvalDraw -> Draw
            Assert.True(SessionAssert.Draw(host.Canvas));

            for (var i = 1; i < cluster.Length; i++)
            {
                host.Device( ).Down(host.Target, cluster[i]);
            }

            Assert.True(SessionAssert.Draw(host.Canvas));
        });
    }

    [Fact]
    public void PalmEraser_FiveFingers_MoveErasesStroke( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };
            var step = TestPoints.Spacing(host) + 1;
            var center = new Point(P1.X + 2 * step, P1.Y);
            var halfLength = TestPoints.Spacing(host) / 16;
            host.Canvas.Strokes.Add(MakeStroke(
                new Point(center.X - halfLength, center.Y),
                new Point(center.X + halfLength, center.Y)));

            for (var i = 0; i < 5; i++)
            {
                host.Device( ).Down(host.Target, new Point(P1.X + i * step, P1.Y));
            }

            Assert.True(SessionAssert.PalmErase(host.Canvas));
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    /// <summary>面积擦单指（EvalDraw）显示橡皮期间切换为墨水工具：橡皮立即隐藏，不等下次触摸或抬手</summary>
    [Fact]
    public void EraseArea_EvalDraw_SwitchTool_HidesEraserImmediately( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };

            host.Device( ).Down(host.Target, P1);
            Assert.True(SessionAssert.Pending(host.Canvas));
            Assert.True(host.Canvas.Eraser.FeedbackVisible);

            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Ink };

            Assert.False(host.Canvas.Eraser.FeedbackVisible);
        });
    }

    /// <summary>面积擦持续擦除（Draw）中切换为高亮工具：橡皮周期立即结束结算，橡皮圈与继续擦除一并终止</summary>
    [Fact]
    public void EraseArea_Draw_SwitchTool_EndsCycle( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };
            var radius = host.Canvas.EraserDiameter / 2;
            var startPoint = new Point(165, 100);
            var drawPoint = TestPoints.BeyondDisplacement(host, startPoint);
            host.Canvas.Strokes.Add(MakeStroke(
                new Point(drawPoint.X - radius * 0.6, 100),
                new Point(drawPoint.X + radius * 0.6, 100)));

            var finger = host.Device( );
            finger.Down(host.Target, startPoint);
            finger.Move(host.Target, drawPoint); // 越过位移阈值进入 Draw
            Assert.True(SessionAssert.Draw(host.Canvas));
            Assert.Empty(host.Canvas.Strokes);

            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Ink };

            Assert.False(host.Canvas.Eraser.FeedbackVisible);
        });
    }

    /// <summary>掌擦是手势不是工具：进行中切换工具橡皮保持显示，抬手才结算隐藏</summary>
    [Fact]
    public void PalmErase_SwitchTool_FeedbackKeepsUntilLift( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };
            var step = TestPoints.Spacing(host) + 1;
            var fingers = new MockTouchDevice[5];

            for (var i = 0; i < fingers.Length; i++)
            {
                fingers[i] = host.Device( );
                fingers[i].Down(host.Target, new Point(P1.X + i * step, P1.Y));
            }

            Assert.True(SessionAssert.PalmErase(host.Canvas));

            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Ink };
            Assert.True(host.Canvas.Eraser.FeedbackVisible);

            for (var i = 0; i < fingers.Length; i++)
            {
                fingers[i].Up(host.Target, new Point(P1.X + i * step, P1.Y));
            }

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.False(host.Canvas.Eraser.FeedbackVisible);
        });
    }
}

