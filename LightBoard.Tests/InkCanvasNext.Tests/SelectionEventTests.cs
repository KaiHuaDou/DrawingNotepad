using System.Windows;
using System.Windows.Ink;

using static InkCanvasNext.Tests.SelectionTestHelpers;

namespace InkCanvasNext.Tests;

/// <summary>选区变化与变换前后事件：取消与改写</summary>
public class SelectionEventTests
{
    [Fact]
    public void SelectionChanging_Cancel_KeepsPreviousSelection( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var first = MakeStroke(new Point(100, 100), new Point(200, 100));
            var second = MakeStroke(new Point(300, 100), new Point(400, 100));
            host.Canvas.Strokes.Add(first);
            host.Canvas.Strokes.Add(second);
            host.Canvas.Select(new StrokeCollection { first });
            host.Canvas.SelectionChanging += (_, e) => e.Cancel = true;

            host.Canvas.Select(new StrokeCollection { second });

            Assert.Same(first, Assert.Single(host.Canvas.SelectedStrokes));
        });
    }

    [Fact]
    public void SelectionChanging_Rewrite_UsesChangedStrokes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var first = MakeStroke(new Point(100, 100), new Point(200, 100));
            var second = MakeStroke(new Point(300, 100), new Point(400, 100));
            host.Canvas.Strokes.Add(first);
            host.Canvas.Strokes.Add(second);
            host.Canvas.SelectionChanging += (_, e) => e.Strokes = [second];

            host.Canvas.Select(new StrokeCollection { first });

            Assert.Same(second, Assert.Single(host.Canvas.SelectedStrokes));
        });
    }

    [Fact]
    public void SelectionChanging_LassoPath_RaisedAndCancelKeepsSelectionEmpty( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };
            host.Canvas.Strokes.Add(MakeStroke(new Point(200, 100), new Point(300, 100)));

            var raised = 0;
            host.Canvas.SelectionChanging += (_, e) =>
            {
                raised++;
                e.Cancel = true;
            };

            var finger = host.Device( );
            finger.Down(host.Target, new Point(150, 50));
            finger.Move(host.Target, new Point(360, 50));
            finger.Move(host.Target, new Point(360, 160));
            finger.Move(host.Target, new Point(150, 160));
            finger.Move(host.Target, new Point(150, 50));
            finger.Up(host.Target, new Point(150, 50));

            Assert.Equal(1, raised);
            Assert.False(host.Canvas.HasSelection);
        });
    }

    [Fact]
    public void SelectionMoving_Cancel_RestoresStroke( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(200, 100), new Point(300, 100));
            var before = host.Canvas.Strokes[0].GetBounds( );
            host.Canvas.SelectionMoving += (_, e) => e.Cancel = true;

            DragSelection(host, 30, 0);

            var after = host.Canvas.Strokes[0].GetBounds( );
            Assert.Equal(before.X, after.X, 6);
            Assert.Equal(before.Y, after.Y, 6);
            Assert.True(host.Canvas.HasSelection);
        });
    }

    [Fact]
    public void SelectionMoving_RewriteRectangle_MovesToTarget( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(200, 100), new Point(300, 100));
            var before = host.Canvas.Strokes[0].GetBounds( );
            host.Canvas.SelectionMoving += (_, e) =>
            {
                e.NewRectangle = new Rect(e.OldRectangle.X + 50, e.OldRectangle.Y, e.OldRectangle.Width, e.OldRectangle.Height);
            };

            DragSelection(host, 30, 0);

            var after = host.Canvas.Strokes[0].GetBounds( );
            Assert.Equal(before.X + 50, after.X, 6);
            Assert.Equal(before.Y, after.Y, 6);
        });
    }

    [Fact]
    public void SelectionResizing_Cancel_RestoresStroke( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(200, 100), new Point(300, 100));
            var before = host.Canvas.Strokes[0].GetBounds( );
            host.Canvas.SelectionResizing += (_, e) => e.Cancel = true;

            DragRightHandle(host, 30);

            var after = host.Canvas.Strokes[0].GetBounds( );
            Assert.Equal(before.Width, after.Width, 6);
            Assert.Equal(before.Left, after.Left, 6);
        });
    }

    [Fact]
    public void SelectionResizing_Commit_RaisesResizedOnly( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(200, 100), new Point(300, 100));
            var moving = 0;
            var resizing = 0;
            var moved = 0;
            var resized = 0;
            host.Canvas.SelectionMoving += (_, _) => moving++;
            host.Canvas.SelectionResizing += (_, _) => resizing++;
            host.Canvas.SelectionMoved += (_, _) => moved++;
            host.Canvas.SelectionResized += (_, _) => resized++;

            DragRightHandle(host, 30);

            Assert.Equal(0, moving);
            Assert.Equal(1, resizing);
            Assert.Equal(0, moved);
            Assert.Equal(1, resized);
        });
    }

    [Fact]
    public void SelectionMoved_RaisedAfterMove( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(200, 100), new Point(300, 100));
            var moved = 0;
            host.Canvas.SelectionMoved += (_, _) => moved++;

            DragSelection(host, 20, 10);

            Assert.Equal(1, moved);
        });
    }

    private static void DragSelection(TouchHost host, double dx, double dy)
    {
        var bounds = host.Canvas.SelectionBounds;
        var start = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
        var finger = host.Device( );

        finger.Down(host.Target, start);
        finger.Move(host.Target, new Point(start.X + dx, start.Y + dy));
        finger.Up(host.Target, new Point(start.X + dx, start.Y + dy));
    }

    private static void DragRightHandle(TouchHost host, double dx)
    {
        var bounds = host.Canvas.SelectionBounds;
        var start = new Point(bounds.Right, bounds.Top + bounds.Height / 2);
        var finger = host.Device( );

        finger.Down(host.Target, start);
        finger.Move(host.Target, new Point(start.X + dx, start.Y));
        finger.Up(host.Target, new Point(start.X + dx, start.Y));
    }
}
