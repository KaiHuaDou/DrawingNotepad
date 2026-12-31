using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

using static InkCanvasNext.Tests.SelectionTestHelpers;

// 对应：LightBoard/InkCanvasNext/SelectionInput.cs
namespace InkCanvasNext.Tests;

/// <summary>选择模式入口：触点分类、点选、套索与手势接管</summary>
public class SelectionInputGestureTests
{
    // Select 模式

    /// <summary>无选区时双指并拢按一般手势迁入双指缩放：本次套索放弃，不产生选区</summary>
    [Fact]
    public void SelectMode_TwoFingersWithoutSelection_EntersPanZoom( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };

            var a = host.Device( );
            a.Down(host.Target, P1);
            Assert.True(SessionAssert.Selection(host.Canvas));

            host.Device( ).Down(host.Target, TestPoints.CloseTo(host, P1));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            a.Move(host.Target, new Point(200, 200));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            Assert.False(host.Canvas.HasSelection);
        });
    }

    [Fact]
    public void SelectMode_ThreeFingers_EntersEvalPan( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };
            var cluster = TestPoints.CloseCluster(host, P1, 3);

            host.Device( ).Down(host.Target, cluster[0]);
            host.Device( ).Down(host.Target, cluster[1]);
            host.Device( ).Down(host.Target, cluster[2]);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
        });
    }

    [Fact]
    public void SelectMode_FiveCloseFingers_EntersPalmErase( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };
            var cluster = TestPoints.CloseCluster(host, P1, 5);

            foreach (var point in cluster)
            {
                host.Device( ).Down(host.Target, point);
            }

            Assert.True(SessionAssert.PalmErase(host.Canvas));
        });
    }

    [Fact]
    public void SelectMode_SingleFinger_DoesNotDrawStroke( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };

            var finger = host.Device( );
            finger.Down(host.Target, P1);
            finger.Move(host.Target, TestPoints.BeyondDisplacement(host, P1));
            finger.Up(host.Target, TestPoints.BeyondDisplacement(host, P1));
            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    /// <summary>点选：落指与抬指之间没有超过采样间距的位移，抬手按触点命中选中该笔</summary>
    [Fact]
    public void SelectMode_TapOnStroke_SelectsIt( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };
            var stroke = MakeStroke(new Point(80, 100), new Point(140, 100));
            host.Canvas.Strokes.Add(stroke);

            var finger = host.Device( );
            finger.Down(host.Target, P1);
            Assert.True(SessionAssert.Selection(host.Canvas));

            finger.Up(host.Target, P1);

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.True(host.Canvas.HasSelection);
            Assert.Same(stroke, Assert.Single(host.Canvas.SelectedStrokes));
        });
    }

    /// <summary>点空白：已有选区时点外部，落指清空选型，抬手无命中保持空选区</summary>
    [Fact]
    public void SelectMode_TapOnEmpty_ClearsSelection( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };
            host.Canvas.Strokes.Add(MakeStroke(new Point(80, 100), new Point(140, 100)));

            var first = host.Device( );
            first.Down(host.Target, P1);
            first.Up(host.Target, P1);
            Assert.True(host.Canvas.HasSelection);

            var empty = new Point(600, 600);
            var second = host.Device( );
            second.Down(host.Target, empty);
            second.Up(host.Target, empty);

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.False(host.Canvas.HasSelection);
        });
    }

    [Fact]
    public void SelectMode_Stamp_SingleFingerSkipsSelection( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Stamp = StampAction.Clone };

            var finger = host.Device( );
            finger.Down(host.Target, P1);
            // 盖章期间选区入口被跳过：单指进入单指绘制上下文，抬手落章（此处无选区，落章为空操作）
            Assert.True(SessionAssert.Pending(host.Canvas));
            finger.Up(host.Target, P1);

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    /// <summary>盖章期间双指并拢：选区入口被压制，双指照常迁入 PanZoom，全程不落章、不产生选区</summary>
    [Fact]
    public void SelectMode_Stamp_TwoCloseFingers_EntersPanZoom( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Stamp = StampAction.Clone };

            var secondPoint = TestPoints.CloseTo(host, P1);
            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, P1);
            Assert.True(SessionAssert.Pending(host.Canvas));

            b.Down(host.Target, secondPoint);
            Assert.True(SessionAssert.Pending(host.Canvas));
            a.Move(host.Target, new Point(P1.X + 40, P1.Y));
            b.Move(host.Target, new Point(secondPoint.X + 40, secondPoint.Y));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            a.Up(host.Target, new Point(P1.X + 40, P1.Y));
            b.Up(host.Target, new Point(secondPoint.X + 40, secondPoint.Y));
            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Empty(host.Canvas.Strokes);
            Assert.Null(host.Canvas.GetSelectionScreenBounds(host.Canvas));
        });
    }

    [Fact]
    public void SelectMode_LassoSelectsStroke_ThenPinchKeepsSelection( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };
            host.Canvas.Strokes.Add(MakeStroke(new Point(200, 150), new Point(250, 350)));

            // 单指绕圈套索选中笔画
            var finger = host.Device( );
            finger.Down(host.Target, new Point(150, 100));
            finger.Move(host.Target, new Point(300, 100));
            finger.Move(host.Target, new Point(300, 400));
            finger.Move(host.Target, new Point(150, 400));
            finger.Move(host.Target, new Point(150, 100));
            finger.Up(host.Target, new Point(150, 100));
            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.NotNull(host.Canvas.GetSelectionScreenBounds(host.Canvas));

            // 已有选区后双指缩放/旋转仍保持 Selection，松开后选区保留
            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, new Point(225, 250));
            Assert.True(SessionAssert.Selection(host.Canvas));
            b.Down(host.Target, new Point(235, 250));
            Assert.True(SessionAssert.Selection(host.Canvas));

            a.Move(host.Target, new Point(245, 260));
            Assert.True(SessionAssert.Selection(host.Canvas));

            a.Up(host.Target, new Point(245, 260));
            b.Up(host.Target, new Point(235, 250));
            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.NotNull(host.Canvas.GetSelectionScreenBounds(host.Canvas));
        });
    }

    /// <summary>套索在途时落第三指：迁入平移评估，本次套索放弃，不产生选区</summary>
    [Fact]
    public void SelectMode_LassoThenSequentialFingers_KeepsSelectionGesture( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };
            host.Canvas.Strokes.Add(MakeStroke(new Point(200, 150), new Point(250, 350)));

            var lassoPoint = new Point(150, 100);
            var lasso = host.Device( );
            lasso.Down(host.Target, lassoPoint);
            lasso.Move(host.Target, new Point(300, 100));
            lasso.Move(host.Target, new Point(300, 400));
            lasso.Move(host.Target, new Point(150, 400));
            lasso.Move(host.Target, lassoPoint);
            Assert.True(SessionAssert.Selection(host.Canvas));

            // 套索已大幅移动，随后落下的两根手指按 Select 工具留在选区手势，不转视口变换
            var secondPoint = TestPoints.CloseTo(host, lassoPoint);
            var thirdPoint = TestPoints.CloseTo(host, secondPoint);
            var second = host.Device( );
            var third = host.Device( );
            second.Down(host.Target, secondPoint);
            third.Down(host.Target, thirdPoint);
            Assert.True(SessionAssert.Selection(host.Canvas));
            Assert.False(SessionAssert.ViewTransform(host.Canvas));

            lasso.Up(host.Target, lassoPoint);
            second.Up(host.Target, secondPoint);
            third.Up(host.Target, thirdPoint);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }
}

