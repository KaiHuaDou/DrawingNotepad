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
            var moved = new Point(140, 120);
            var finger = host.Device( );

            Assert.Empty(host.Canvas.CaptureDebugSnapshot( ).LineEraserCursors);

            finger.Down(host.Target, P1);
            Assert.Equal(P1, Assert.Single(host.Canvas.CaptureDebugSnapshot( ).LineEraserCursors));

            finger.Move(host.Target, moved);
            Assert.Equal(moved, Assert.Single(host.Canvas.CaptureDebugSnapshot( ).LineEraserCursors));

            finger.Up(host.Target, moved);
            Assert.Empty(host.Canvas.CaptureDebugSnapshot( ).LineEraserCursors);
        });
    }

    [Fact]
    public void EraseStroke_SecondFinger_KeepsBothCursors( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var secondPoint = TestPoints.CloseTo(host, P1);
            var first = host.Device( );
            var second = host.Device( );

            first.Down(host.Target, P1);
            Assert.Equal(P1, Assert.Single(host.Canvas.CaptureDebugSnapshot( ).LineEraserCursors));

            second.Down(host.Target, secondPoint);
            var snapshot = host.Canvas.CaptureDebugSnapshot( );
            Assert.Equal(2, snapshot.Sessions.Length);
            Assert.All(snapshot.Sessions, session =>
            {
                Assert.True(session.Position.IsToolErase);
                Assert.Equal(1, session.Fingers);
            });
            Assert.Contains(P1, snapshot.LineEraserCursors);
            Assert.Contains(secondPoint, snapshot.LineEraserCursors);

            second.Up(host.Target, secondPoint);
            Assert.Equal(P1, Assert.Single(host.Canvas.CaptureDebugSnapshot( ).LineEraserCursors));
            first.Up(host.Target, P1);
            Assert.Empty(host.Canvas.CaptureDebugSnapshot( ).LineEraserCursors);
        });
    }

    [Fact]
    public void EraseStroke_TouchBlank_NoHistoryEntry( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var stroke = MakeStroke(new Point(500, 500), new Point(560, 500));
            host.Canvas.Strokes.Add(stroke);
            var positionBefore = host.Canvas.Position;

            var operations = 0;
            host.Canvas.OperationCompleted += (_, e) =>
            {
                if (e.Operation == InkCanvasOperation.Erase)
                {
                    operations++;
                }
            };

            var finger = host.Device( );
            finger.Down(host.Target, P1);
            finger.Move(host.Target, new Point(200, 200));
            finger.Up(host.Target, new Point(200, 200));

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Same(stroke, Assert.Single(host.Canvas.Strokes));
            Assert.Equal(positionBefore, host.Canvas.Position);
            Assert.Equal(0, operations);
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
            var stroke = MakeStroke(new Point(50, P1.Y), new Point(150, P1.Y));
            host.Canvas.Strokes.Add(stroke);
            var finger = host.Device( );

            finger.Down(host.Target, P1);
            Assert.Equal((byte) 127, stroke.DrawingAttributes.Color.A);
            Assert.Single(host.Canvas.CaptureDebugSnapshot( ).LineEraserCursors);

            host.Mode = InkCanvasNextMode.Ink;

            Assert.Equal((byte) 255, stroke.DrawingAttributes.Color.A);
            Assert.Same(stroke, Assert.Single(host.Canvas.Strokes));
            Assert.Empty(host.Canvas.CaptureDebugSnapshot( ).LineEraserCursors);

            finger.Up(host.Target, P1);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void EraseStroke_TwoCloseFingers_ActivateTwoLineErasers( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var firstStroke = MakeStroke(new Point(20, P1.Y), new Point(180, P1.Y));
            var secondPoint = new Point(P1.X, P1.Y + 100);
            var secondStroke = MakeStroke(new Point(20, secondPoint.Y), new Point(180, secondPoint.Y));
            host.Canvas.Strokes.Add(firstStroke);
            host.Canvas.Strokes.Add(secondStroke);
            var first = host.Device( );
            var second = host.Device( );

            first.Down(host.Target, P1);
            Assert.Equal((byte) 127, firstStroke.DrawingAttributes.Color.A);
            second.Down(host.Target, secondPoint);

            var snapshot = host.Canvas.CaptureDebugSnapshot( );
            Assert.Equal(2, snapshot.Sessions.Length);
            Assert.All(snapshot.Sessions, session =>
            {
                Assert.True(session.Position.IsToolErase);
                Assert.Equal(1, session.Fingers);
            });
            Assert.Contains(P1, snapshot.LineEraserCursors);
            Assert.Contains(secondPoint, snapshot.LineEraserCursors);
            Assert.Equal((byte) 127, firstStroke.DrawingAttributes.Color.A);
            Assert.Equal((byte) 127, secondStroke.DrawingAttributes.Color.A);

            second.Up(host.Target, secondPoint);
            Assert.Contains(firstStroke, host.Canvas.Strokes);
            Assert.DoesNotContain(secondStroke, host.Canvas.Strokes);
            Assert.Equal(P1, Assert.Single(host.Canvas.CaptureDebugSnapshot( ).LineEraserCursors));

            first.Up(host.Target, P1);
            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void EraseStroke_SecondFingerAfterDraw_StartsSecondLineEraser( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var firstStroke = MakeStroke(new Point(50, P1.Y), new Point(150, P1.Y));
            var secondY = P1.Y + 100;
            var secondStroke = MakeStroke(new Point(100, secondY), new Point(160, secondY));
            host.Canvas.Strokes.Add(firstStroke);
            host.Canvas.Strokes.Add(secondStroke);
            var moved = TestPoints.BeyondDisplacement(host, P1);
            var secondPoint = new Point(moved.X, secondY);
            var finger = host.Device( );
            var second = host.Device( );

            finger.Down(host.Target, P1);
            finger.Move(host.Target, moved);
            Assert.True(SessionAssert.Draw(host.Canvas));
            Assert.Equal((byte) 127, firstStroke.DrawingAttributes.Color.A);

            second.Down(host.Target, secondPoint);

            Assert.True(SessionAssert.Draw(host.Canvas));
            Assert.Equal(2, host.Canvas.CaptureDebugSnapshot( ).Sessions.Length);
            Assert.Equal((byte) 127, firstStroke.DrawingAttributes.Color.A);
            Assert.Equal((byte) 127, secondStroke.DrawingAttributes.Color.A);

            second.Up(host.Target, secondPoint);
            Assert.True(SessionAssert.Draw(host.Canvas));
            Assert.Contains(firstStroke, host.Canvas.Strokes);
            Assert.DoesNotContain(secondStroke, host.Canvas.Strokes);
            Assert.Equal((byte) 127, firstStroke.DrawingAttributes.Color.A);

            finger.Up(host.Target, moved);
            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Empty(host.Canvas.Strokes);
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
            var start = new Point(100, 100);
            var end = new Point(180, 100);
            var stroke = MakeStroke(
                host.Canvas.TranslatePoint(start, host.Canvas.InkHost),
                host.Canvas.TranslatePoint(end, host.Canvas.InkHost));
            host.Canvas.Strokes.Add(stroke);
            var pointer = host.Canvas.MousePointer;

            pointer.Down(start);
            Assert.Equal((byte) 127, stroke.DrawingAttributes.Color.A);
            Assert.Single(host.Canvas.CaptureDebugSnapshot( ).LineEraserCursors);
            Assert.Single(host.Canvas.Strokes);

            pointer.Move(end);
            pointer.Up(end);

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Empty(host.Canvas.CaptureDebugSnapshot( ).LineEraserCursors);
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void EraseStroke_DisabledViewTransform_TwoFingers_ActivateTwoLineErasers( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = false });
            host.Mode = InkCanvasNextMode.EraseStroke;
            var firstStroke = MakeStroke(new Point(50, 100), new Point(150, 100));
            var secondStroke = MakeStroke(new Point(50, 200), new Point(150, 200));
            host.Canvas.Strokes.Add(firstStroke);
            host.Canvas.Strokes.Add(secondStroke);
            var first = host.Device( );
            var second = host.Device( );

            first.Down(host.Target, P1);
            second.Down(host.Target, new Point(P1.X, P1.Y + 100));

            var sessions = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            Assert.Equal(2, sessions.Length);
            Assert.All(sessions, session =>
            {
                Assert.True(session.Position.IsToolErase);
                Assert.Equal(1, session.Fingers);
            });
            var cursors = host.Canvas.CaptureDebugSnapshot( ).LineEraserCursors;
            Assert.Contains(P1, cursors);
            Assert.Contains(new Point(P1.X, P1.Y + 100), cursors);
            Assert.Equal((byte) 127, firstStroke.DrawingAttributes.Color.A);
            Assert.Equal((byte) 127, secondStroke.DrawingAttributes.Color.A);

            first.Up(host.Target, P1);
            Assert.Single(host.Canvas.CaptureDebugSnapshot( ).LineEraserCursors);
            Assert.DoesNotContain(firstStroke, host.Canvas.Strokes);
            Assert.Contains(secondStroke, host.Canvas.Strokes);
            second.Up(host.Target, new Point(P1.X, P1.Y + 100));

            Assert.Empty(host.Canvas.Strokes);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void EraseStroke_EnabledViewTransform_FarFingers_ActivateTwoLineErasers( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var far = TestPoints.FarFrom(host, P1);
            var firstStroke = MakeStroke(new Point(50, P1.Y), new Point(150, P1.Y));
            var secondStroke = MakeStroke(new Point(far.X - 50, far.Y), new Point(far.X + 50, far.Y));
            host.Canvas.Strokes.Add(firstStroke);
            host.Canvas.Strokes.Add(secondStroke);
            var first = host.Device( );
            var second = host.Device( );

            first.Down(host.Target, P1);
            second.Down(host.Target, far);

            var snapshot = host.Canvas.CaptureDebugSnapshot( );
            Assert.Equal(2, snapshot.Sessions.Length);
            Assert.All(snapshot.Sessions, session =>
            {
                Assert.True(session.Position.IsToolErase);
                Assert.Equal(1, session.Fingers);
            });
            Assert.Single(snapshot.LineEraserCursors);
            Assert.Equal((byte) 127, firstStroke.DrawingAttributes.Color.A);
            Assert.Equal((byte) 127, secondStroke.DrawingAttributes.Color.A);

            first.Up(host.Target, P1);
            second.Up(host.Target, far);

            Assert.Empty(host.Canvas.Strokes);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void EraseStroke_TwoErasers_SharedStroke_DimsOnce_AndUndoRestoresOriginal( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = false });
            host.Mode = InkCanvasNextMode.EraseStroke;
            var stroke = MakeStroke(new Point(20, P1.Y), new Point(380, P1.Y));
            host.Canvas.Strokes.Add(stroke);
            var first = host.Device( );
            var second = host.Device( );
            var secondPoint = new Point(300, P1.Y);

            first.Down(host.Target, P1);
            second.Down(host.Target, secondPoint);
            Assert.Equal((byte) 127, stroke.DrawingAttributes.Color.A);

            first.Up(host.Target, P1);
            Assert.Empty(host.Canvas.Strokes);
            Assert.Single(host.Canvas.CaptureDebugSnapshot( ).LineEraserCursors);

            second.Up(host.Target, secondPoint);
            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Equal(2, host.Canvas.Position);

            host.Canvas.Undo( );
            Assert.Same(stroke, Assert.Single(host.Canvas.Strokes));
            Assert.Equal((byte) 255, stroke.DrawingAttributes.Color.A);
        });
    }

    [Fact]
    public void EraseStroke_CloseFingers_SharedStroke_DimsOnce_AndUndoRestoresOriginal( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var stroke = MakeStroke(new Point(20, P1.Y), new Point(380, P1.Y));
            host.Canvas.Strokes.Add(stroke);
            var secondPoint = new Point(P1.X + 100, P1.Y);
            var first = host.Device( );
            var second = host.Device( );

            first.Down(host.Target, P1);
            second.Down(host.Target, secondPoint);
            Assert.Equal((byte) 127, stroke.DrawingAttributes.Color.A);
            Assert.Equal(2, host.Canvas.CaptureDebugSnapshot( ).Sessions.Length);

            first.Up(host.Target, P1);
            Assert.Empty(host.Canvas.Strokes);
            Assert.Equal(secondPoint, Assert.Single(host.Canvas.CaptureDebugSnapshot( ).LineEraserCursors));

            second.Up(host.Target, secondPoint);
            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Equal(2, host.Canvas.Position);

            host.Canvas.Undo( );
            Assert.Same(stroke, Assert.Single(host.Canvas.Strokes));
            Assert.Equal((byte) 255, stroke.DrawingAttributes.Color.A);
        });
    }

    [Fact]
    public void EraseStroke_TwoErasers_SharedStroke_CancelKeepsOtherMarker( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = false });
            host.Mode = InkCanvasNextMode.EraseStroke;
            var stroke = MakeStroke(new Point(20, P1.Y), new Point(380, P1.Y));
            host.Canvas.Strokes.Add(stroke);
            host.Canvas.StrokeErasing += (_, e) => e.Cancel = true;
            var first = host.Device( );
            var second = host.Device( );
            var secondPoint = new Point(300, P1.Y);

            first.Down(host.Target, P1);
            second.Down(host.Target, secondPoint);
            first.Up(host.Target, P1);

            Assert.Same(stroke, Assert.Single(host.Canvas.Strokes));
            Assert.Equal((byte) 127, stroke.DrawingAttributes.Color.A);

            second.Up(host.Target, secondPoint);
            Assert.Same(stroke, Assert.Single(host.Canvas.Strokes));
            Assert.Equal((byte) 255, stroke.DrawingAttributes.Color.A);
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EraseStroke_TwoErasers_UndoFollowsLiftOrder(bool firstLiftedFirst)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = false });
            host.Mode = InkCanvasNextMode.EraseStroke;
            var firstStroke = MakeStroke(new Point(50, P1.Y), new Point(150, P1.Y));
            var secondPoint = new Point(600, P1.Y);
            var secondStroke = MakeStroke(new Point(550, P1.Y), new Point(650, P1.Y));
            host.Canvas.Strokes.Add(firstStroke);
            host.Canvas.Strokes.Add(secondStroke);
            var first = host.Device( );
            var second = host.Device( );
            first.Down(host.Target, P1);
            second.Down(host.Target, secondPoint);

            if (firstLiftedFirst)
            {
                first.Up(host.Target, P1);
                second.Up(host.Target, secondPoint);
            }
            else
            {
                second.Up(host.Target, secondPoint);
                first.Up(host.Target, P1);
            }

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Empty(host.Canvas.Strokes);

            var last = firstLiftedFirst ? secondStroke : firstStroke;
            var earlier = firstLiftedFirst ? firstStroke : secondStroke;
            host.Canvas.Undo( );
            Assert.Same(last, Assert.Single(host.Canvas.Strokes));
            Assert.DoesNotContain(earlier, host.Canvas.Strokes);

            host.Canvas.Undo( );
            Assert.Equal(2, host.Canvas.Strokes.Count);
            Assert.Contains(firstStroke, host.Canvas.Strokes);
            Assert.Contains(secondStroke, host.Canvas.Strokes);
        });
    }

    private static Stroke MakeStroke(params Point[] points)
    {
        return new Stroke(
            [.. points.Select(p => new StylusPoint(p.X, p.Y, 0.5f))],
            new DrawingAttributes { Color = Colors.Black, Width = 3, Height = 3 });
    }
}
