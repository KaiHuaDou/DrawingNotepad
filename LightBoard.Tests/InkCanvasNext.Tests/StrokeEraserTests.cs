using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace InkCanvasNext.Tests;

/// <summary>按笔画擦单指路径：轨迹命中后半透明标记，抬手提交删除，取消路径恢复原样</summary>
public class StrokeEraserTests
{
    private static readonly Point P1 = new(100, 100);

    [Fact]
    public void EraseStroke_SingleFingerDrag_MarksThenDeletes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var horizontal = MakeStroke(new Point(50, P1.Y), new Point(150, P1.Y));
            var vertical = MakeStroke(new Point(140, 150), new Point(140, 250));
            var far = MakeStroke(new Point(500, 500), new Point(560, 500));
            host.Canvas.Strokes.Add(horizontal);
            host.Canvas.Strokes.Add(vertical);
            host.Canvas.Strokes.Add(far);

            var operations = 0;
            host.Canvas.OperationCompleted += (_, e) =>
            {
                if (e.Operation == InkCanvasOperation.Erase)
                {
                    operations++;
                }
            };
            var positionBefore = host.Canvas.Position;
            var finger = host.Device( );

            finger.Down(host.Target, P1);
            Assert.Equal((byte) 127, horizontal.DrawingAttributes.Color.A);
            Assert.Equal((byte) 255, vertical.DrawingAttributes.Color.A);
            Assert.Equal(3, host.Canvas.Strokes.Count);

            finger.Move(host.Target, new Point(140, P1.Y));
            Assert.True(SessionAssert.Draw(host.Canvas));
            finger.Move(host.Target, new Point(140, 250));

            Assert.Equal((byte) 127, horizontal.DrawingAttributes.Color.A);
            Assert.Equal((byte) 127, vertical.DrawingAttributes.Color.A);
            Assert.Equal((byte) 255, far.DrawingAttributes.Color.A);
            Assert.Equal(3, host.Canvas.Strokes.Count);

            finger.Up(host.Target, new Point(140, 250));

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Same(far, Assert.Single(host.Canvas.Strokes));
            Assert.Equal(positionBefore + 1, host.Canvas.Position);
            Assert.Equal(1, operations);

            host.Canvas.Undo( );

            Assert.Equal(3, host.Canvas.Strokes.Count);
            Assert.Contains(horizontal, host.Canvas.Strokes);
            Assert.Contains(vertical, host.Canvas.Strokes);
            Assert.Equal((byte) 255, horizontal.DrawingAttributes.Color.A);
            Assert.Equal((byte) 255, vertical.DrawingAttributes.Color.A);
        });
    }

    [Fact]
    public void EraseStroke_SingleFingerDrag_UpdatesCursor( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var mark = (FrameworkElement) host.Canvas.FindName("LineEraserMark");
            var offset = (TranslateTransform) host.Canvas.FindName("LineEraserOffset");
            var moved = new Point(140, 120);
            var finger = host.Device( );

            Assert.Equal(Visibility.Collapsed, mark.Visibility);

            finger.Down(host.Target, P1);
            Assert.Equal(Visibility.Visible, mark.Visibility);
            Assert.Equal(P1.X - mark.Width / 2, offset.X, 4);
            Assert.Equal(P1.Y - mark.Height / 2, offset.Y, 4);

            finger.Move(host.Target, moved);
            Assert.Equal(Visibility.Visible, mark.Visibility);
            Assert.Equal(moved.X - mark.Width / 2, offset.X, 4);
            Assert.Equal(moved.Y - mark.Height / 2, offset.Y, 4);

            finger.Up(host.Target, moved);
            Assert.Equal(Visibility.Collapsed, mark.Visibility);
        });
    }

    [Fact]
    public void EraseStroke_SecondFinger_HidesCursor( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var mark = (FrameworkElement) host.Canvas.FindName("LineEraserMark");
            var secondPoint = TestPoints.CloseTo(host, P1);
            var first = host.Device( );
            var second = host.Device( );

            first.Down(host.Target, P1);
            Assert.Equal(Visibility.Visible, mark.Visibility);

            second.Down(host.Target, secondPoint);
            Assert.Equal(Visibility.Collapsed, mark.Visibility);

            second.Up(host.Target, secondPoint);
            first.Up(host.Target, P1);
            Assert.Equal(Visibility.Collapsed, mark.Visibility);
        });
    }

    [Fact]
    public void EraseStroke_DragFromBlank_CrossesStroke( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var stroke = MakeStroke(new Point(200, 50), new Point(200, 250));
            host.Canvas.Strokes.Add(stroke);
            var finger = host.Device( );

            finger.Down(host.Target, new Point(100, 200));
            Assert.Equal((byte) 255, stroke.DrawingAttributes.Color.A);

            finger.Move(host.Target, new Point(250, 200));
            Assert.Equal((byte) 127, stroke.DrawingAttributes.Color.A);
            Assert.Same(stroke, Assert.Single(host.Canvas.Strokes));

            finger.Up(host.Target, new Point(250, 200));
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void EraseStroke_ResetTouchState_RestoresAttributes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var stroke = MakeStroke(new Point(50, P1.Y), new Point(150, P1.Y));
            host.Canvas.Strokes.Add(stroke);
            var finger = host.Device( );

            finger.Down(host.Target, P1);
            Assert.Equal((byte) 127, stroke.DrawingAttributes.Color.A);

            host.Canvas.ResetTouchState( );

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Same(stroke, Assert.Single(host.Canvas.Strokes));
            Assert.Equal((byte) 255, stroke.DrawingAttributes.Color.A);
        });
    }

    [Fact]
    public void EraseStroke_ToolSwitch_RestoresAttributes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var mark = (FrameworkElement) host.Canvas.FindName("LineEraserMark");
            var stroke = MakeStroke(new Point(50, P1.Y), new Point(150, P1.Y));
            host.Canvas.Strokes.Add(stroke);
            var finger = host.Device( );

            finger.Down(host.Target, P1);
            Assert.Equal((byte) 127, stroke.DrawingAttributes.Color.A);
            Assert.Equal(Visibility.Visible, mark.Visibility);

            host.Mode = InkCanvasNextMode.Ink;

            Assert.Equal((byte) 255, stroke.DrawingAttributes.Color.A);
            Assert.Same(stroke, Assert.Single(host.Canvas.Strokes));
            Assert.Equal(Visibility.Collapsed, mark.Visibility);

            finger.Up(host.Target, P1);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void EraseStroke_SecondCloseFinger_EntersPanZoomAndRestores( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var stroke = MakeStroke(new Point(50, P1.Y), new Point(150, P1.Y));
            host.Canvas.Strokes.Add(stroke);
            var secondPoint = TestPoints.CloseTo(host, P1);
            var first = host.Device( );
            var second = host.Device( );

            first.Down(host.Target, P1);
            Assert.Equal((byte) 127, stroke.DrawingAttributes.Color.A);

            second.Down(host.Target, secondPoint);

            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            Assert.Equal((byte) 255, stroke.DrawingAttributes.Color.A);
            Assert.Single(host.Canvas.Strokes);

            second.Up(host.Target, secondPoint);
            first.Up(host.Target, P1);
            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Single(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void EraseStroke_SecondFingerAfterDraw_RestoresAndKeepsStroke( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var stroke = MakeStroke(new Point(50, P1.Y), new Point(250, P1.Y));
            host.Canvas.Strokes.Add(stroke);
            var moved = TestPoints.BeyondDisplacement(host, P1);
            var secondPoint = new Point(moved.X + 1, moved.Y);
            var finger = host.Device( );
            var second = host.Device( );

            finger.Down(host.Target, P1);
            finger.Move(host.Target, moved);
            Assert.True(SessionAssert.Draw(host.Canvas));
            Assert.Equal((byte) 127, stroke.DrawingAttributes.Color.A);

            second.Down(host.Target, secondPoint);

            Assert.True(SessionAssert.Draw(host.Canvas));
            Assert.Equal((byte) 255, stroke.DrawingAttributes.Color.A);
            Assert.Single(host.Canvas.Strokes);

            second.Up(host.Target, secondPoint);
            Assert.True(SessionAssert.Draw(host.Canvas));
            Assert.Equal((byte) 255, stroke.DrawingAttributes.Color.A);

            finger.Up(host.Target, moved);
            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Same(stroke, Assert.Single(host.Canvas.Strokes));
        });
    }

    [Fact]
    public void EraseStroke_StrokeErasingCancel_KeepsCanceledStroke( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var horizontal = MakeStroke(new Point(50, P1.Y), new Point(150, P1.Y));
            var vertical = MakeStroke(new Point(140, 150), new Point(140, 250));
            host.Canvas.Strokes.Add(horizontal);
            host.Canvas.Strokes.Add(vertical);
            host.Canvas.StrokeErasing += (_, e) => e.Cancel = ReferenceEquals(e.Stroke, horizontal);
            var finger = host.Device( );

            finger.Down(host.Target, P1);
            finger.Move(host.Target, new Point(140, P1.Y));
            finger.Move(host.Target, new Point(140, 250));
            finger.Up(host.Target, new Point(140, 250));

            Assert.Same(horizontal, Assert.Single(host.Canvas.Strokes));
            Assert.Equal((byte) 255, horizontal.DrawingAttributes.Color.A);

            host.Canvas.Undo( );
            Assert.Equal(2, host.Canvas.Strokes.Count);
            Assert.Contains(vertical, host.Canvas.Strokes);
            Assert.Equal((byte) 255, vertical.DrawingAttributes.Color.A);
        });
    }

    [Fact]
    public void EraseStroke_MousePointer_MarksAndDeletes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var mark = (FrameworkElement) host.Canvas.FindName("LineEraserMark");
            var start = new Point(100, 100);
            var end = new Point(180, 100);
            var stroke = MakeStroke(
                host.Canvas.TranslatePoint(start, host.Canvas.InnerCanvas),
                host.Canvas.TranslatePoint(end, host.Canvas.InnerCanvas));
            host.Canvas.Strokes.Add(stroke);
            var pointer = host.Canvas.MousePointer;

            pointer.Down(start);
            Assert.Equal((byte) 127, stroke.DrawingAttributes.Color.A);
            Assert.Equal(Visibility.Visible, mark.Visibility);
            Assert.Single(host.Canvas.Strokes);

            pointer.Move(end);
            pointer.Up(end);

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Equal(Visibility.Collapsed, mark.Visibility);
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    private static Stroke MakeStroke(params Point[] points)
    {
        return new Stroke(
            [.. points.Select(p => new StylusPoint(p.X, p.Y, 0.5f))],
            new DrawingAttributes { Color = Colors.Black, Width = 3, Height = 3 });
    }
}
