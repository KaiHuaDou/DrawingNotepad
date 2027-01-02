using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace InkCanvasNext.Tests;

/// <summary>
/// 鼠标路径测试：可写模式下各工具经合成触点进入触摸状态机，
/// 只读模式不产生合成触点
/// 翻译层用 RaiseEvent 冒烟（位置取真实光标，仅断言状态与 Handled）；
/// 状态机行为用 MousePointer 直驱（坐标精确，与触摸测试同约定）
/// </summary>
public class MouseMachineTests
{
    private static readonly Point P1 = new(100, 100);

    // 翻译层冒烟

    [Fact]
    public void ShapeTool_MouseDown_EntersEvalDraw_AndHandled( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Segment;

            host.Target.RaiseEvent(LeftButton(Mouse.PreviewMouseDownEvent));
            Assert.True(SessionAssert.Pending(host.Canvas));

            host.Target.RaiseEvent(LeftButton(Mouse.PreviewMouseUpEvent));
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void InkTool_MouseDown_EntersPending( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Ink;

            host.Target.RaiseEvent(LeftButton(Mouse.PreviewMouseDownEvent));
            Assert.True(SessionAssert.Pending(host.Canvas));

            host.Target.RaiseEvent(LeftButton(Mouse.PreviewMouseUpEvent));
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    /// <summary>墨迹工具鼠标按下后拖动，抬手提交笔画</summary>
    [Fact]
    public void InkTool_MouseDrag_CommitsStroke( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Ink;
            var pointer = host.Canvas.MousePointer;
            var start = RootOf(host, new Point(100, 100));
            var beyond = TestPoints.BeyondDisplacement(host, start);

            pointer.Down(start);
            pointer.Move(beyond);
            Assert.True(SessionAssert.Draw(host.Canvas));

            pointer.Move(RootOf(host, new Point(240, 100)));
            pointer.Up(RootOf(host, new Point(240, 100)));

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Single(host.Canvas.Strokes);
        });
    }

    // 状态机集成（MousePointer 直驱）

    [Fact]
    public void ShapeLine_Mouse_CommitsStrokeAtUp( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Segment;
            var pointer = host.Canvas.MousePointer;
            var moved = TestPoints.BeyondDisplacement(host, P1);

            pointer.Down(P1);
            pointer.Move(moved);
            Assert.True(SessionAssert.Draw(host.Canvas));
            pointer.Up(moved);

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Single(host.Canvas.Strokes);
        });
    }

    /// <summary>面积擦鼠标单击：按下即擦掉指针下的笔画，无须拖动</summary>
    [Fact]
    public void AreaErase_MouseClick_ErasesAtDown( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };
            host.Canvas.Strokes.Add(MakeStroke(new Point(170, 100), new Point(190, 100)));
            var pointer = host.Canvas.MousePointer;
            var downAt = RootOf(host, new Point(155, 100));

            pointer.Down(downAt);
            Assert.True(SessionAssert.Pending(host.Canvas));
            Assert.Empty(host.Canvas.Strokes);

            pointer.Up(downAt);
            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.False(host.Canvas.Eraser.FeedbackVisible);
        });
    }

    [Fact]
    public void Select_Mouse_LassoSelectsStroke( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };
            host.Canvas.Strokes.Add(MakeStroke(new Point(200, 150), new Point(250, 350)));
            var pointer = host.Canvas.MousePointer;

            pointer.Down(RootOf(host, new Point(150, 100)));
            pointer.Move(RootOf(host, new Point(300, 100)));
            pointer.Move(RootOf(host, new Point(300, 400)));
            pointer.Move(RootOf(host, new Point(150, 400)));
            pointer.Move(RootOf(host, new Point(150, 100)));
            pointer.Up(RootOf(host, new Point(150, 100)));

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.NotNull(host.Canvas.GetSelectionScreenBounds(host.Canvas));
        });
    }

    /// <summary>盖章在抬手位置落章（合流后的统一时机）：按下不落，抬手克隆已选笔画</summary>
    [Fact]
    public void Stamp_Mouse_CommitsAtUp_NotAtDown( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };
            host.Canvas.Strokes.Add(MakeStroke(new Point(200, 150), new Point(250, 350)));

            var pointer = host.Canvas.MousePointer;
            LassoSelectStroke(host, pointer);
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Stamp = StampAction.Clone };

            var downAt = RootOf(host, P1);
            pointer.Down(downAt);
            Assert.True(SessionAssert.Pending(host.Canvas));
            Assert.Single(host.Canvas.Strokes); // 按下不落章

            pointer.Up(TestPoints.CloseTo(host, downAt));

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Equal(2, host.Canvas.Strokes.Count); // 抬手落章，克隆一份
        });
    }

    [Fact]
    public void Stamp_Mouse_Drag_CommitsAtLiftPoint( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };
            host.Canvas.Strokes.Add(MakeStroke(new Point(200, 150), new Point(250, 350)));

            var pointer = host.Canvas.MousePointer;
            LassoSelectStroke(host, pointer);
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Stamp = StampAction.Clone };

            var start = RootOf(host, P1);
            var end = RootOf(host, new Point(260, 220));
            pointer.Down(start);
            pointer.Move(RootOf(host, new Point(180, 160)));
            pointer.Move(end);
            pointer.Up(end);

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Equal(2, host.Canvas.Strokes.Count);
        });
    }

    [Fact]
    public void MouseSequence_ResetTouchState_AllowsNextDown( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Segment;
            var start = new Point(100, 100);

            host.Canvas.MousePointer.Down(start);
            Assert.True(SessionAssert.Pending(host.Canvas));

            host.Canvas.ResetTouchState( );
            Assert.True(SessionAssert.Idle(host.Canvas));

            host.Canvas.MousePointer.Down(start);
            Assert.True(SessionAssert.Pending(host.Canvas));
            host.Canvas.MousePointer.Up(start);
        });
    }

    [Fact]
    public void MouseSequence_LostTouchCapture_ResetsDevice( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Segment;
            var pointer = host.Canvas.MousePointer;
            var start = new Point(100, 100);

            pointer.Down(start);
            Assert.True(pointer.IsDown);

            Assert.True(host.Target.ReleaseTouchCapture(pointer));
            Assert.False(pointer.IsDown);

            pointer.Down(start);
            Assert.True(SessionAssert.Pending(host.Canvas));
            pointer.Up(start);
        });
    }

    /// <summary>用单指套索选中一条经过 (150,100)-(360,400) 区域的笔画</summary>
    private static void LassoSelectStroke(TouchHost host, SyntheticTouchDevice pointer)
    {
        pointer.Down(RootOf(host, new Point(150, 100)));
        pointer.Move(RootOf(host, new Point(300, 100)));
        pointer.Move(RootOf(host, new Point(300, 400)));
        pointer.Move(RootOf(host, new Point(150, 400)));
        pointer.Move(RootOf(host, new Point(150, 100)));
        pointer.Up(RootOf(host, new Point(150, 100)));

        Assert.True(SessionAssert.Idle(host.Canvas));
        Assert.True(host.Canvas.HasSelection);
    }

    /// <summary>合成触点按布局换算坐标：把画布坐标反推为控件根坐标，供设备输入使用</summary>
    private static Point RootOf(TouchHost host, Point canvasPoint)
    {
        return host.Canvas.InkHost.TranslatePoint(canvasPoint, host.Canvas);
    }

    private static MouseButtonEventArgs LeftButton(RoutedEvent routedEvent)
    {
        return new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
        {
            RoutedEvent = routedEvent
        };
    }

    private static Stroke MakeStroke(params Point[] points)
    {
        return new Stroke(
            [.. points.Select(p => new StylusPoint(p.X, p.Y, 0.5f))],
            new DrawingAttributes { Color = Colors.Black, Width = 3, Height = 3 });
    }
}
