using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;

using static InkCanvasNext.Tests.SelectionTestHelpers;

namespace InkCanvasNext.Tests;

/// <summary>选区查询、编程选择与全选/取消选择命令</summary>
public class SelectionApiTests
{
    [Fact]
    public void SelectionBounds_SelectedStroke_ReturnsContentBounds( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(200, 100), new Point(300, 100));

            var expected = host.Canvas.SelectedStrokes[0].GetBounds( );

            Assert.Equal(expected, host.Canvas.SelectionBounds);
        });
    }

    [Fact]
    public void SelectionBounds_NoSelection_ReturnsEmpty( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            Assert.Equal(Rect.Empty, host.Canvas.SelectionBounds);
        });
    }

    [Fact]
    public void Select_Stroke_SwitchesToSelectMode( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var stroke = MakeStroke(new Point(100, 100), new Point(200, 100));
            host.Canvas.Strokes.Add(stroke);

            host.Canvas.Select([stroke]);

            Assert.Equal(InkCanvasNextMode.Select, host.Canvas.DrawingAttributes.Mode);
            Assert.Same(stroke, Assert.Single(host.Canvas.SelectedStrokes));
        });
    }

    [Fact]
    public void Select_Empty_ClearsSelection( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(200, 100), new Point(300, 100));

            host.Canvas.Select([]);

            Assert.False(host.Canvas.HasSelection);
        });
    }

    [Fact]
    public void Select_ReadOnly_DoesNotChangeSelection( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var stroke = MakeStroke(new Point(100, 100), new Point(200, 100));
            host.Canvas.Strokes.Add(stroke);
            host.Canvas.IsReadOnly = true;

            host.Canvas.Select([stroke]);

            Assert.False(host.Canvas.HasSelection);
        });
    }

    [Fact]
    public void HitTestSelection_CornerAndInside( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(200, 100), new Point(300, 100));
            var bounds = host.Canvas.SelectionBounds;
            var center = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);

            Assert.Equal(SelectionHitResult.TopLeft, host.Canvas.HitTestSelection(bounds.TopLeft));
            Assert.Equal(SelectionHitResult.Selection, host.Canvas.HitTestSelection(center));
        });
    }

    [Fact]
    public void HitTestSelection_MoveDisabled_InsideReturnsNone( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(200, 100), new Point(300, 100));
            var bounds = host.Canvas.SelectionBounds;
            var center = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);

            host.Canvas.MoveEnabled = false;

            Assert.Equal(SelectionHitResult.None, host.Canvas.HitTestSelection(center));
        });
    }

    [Fact]
    public void HitTestSelection_ResizeDisabled_CornerReturnsNone( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(200, 100), new Point(300, 100));
            var bounds = host.Canvas.SelectionBounds;

            host.Canvas.ResizeEnabled = false;

            Assert.Equal(SelectionHitResult.None, host.Canvas.HitTestSelection(bounds.TopLeft));
        });
    }

    [Fact]
    public void HitTestSelection_RotateDisabled_RotateHandleReturnsNone( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(200, 100), new Point(300, 100));
            var bounds = host.Canvas.SelectionBounds;
            var rotate = SelectionHandles.RotateHandleCenter(
                bounds,
                host.Canvas.ViewportContent,
                host.Canvas.CurrentScale);

            Assert.Equal(SelectionHitResult.Rotate, host.Canvas.HitTestSelection(rotate));

            host.Canvas.RotateEnabled = false;

            Assert.Equal(SelectionHitResult.None, host.Canvas.HitTestSelection(rotate));
        });
    }

    [Fact]
    public void SelectAllCommand_SelectsEveryStroke( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.Strokes.Add(MakeStroke(new Point(100, 100), new Point(200, 100)));
            host.Canvas.Strokes.Add(MakeStroke(new Point(300, 100), new Point(400, 100)));

            InkCanvasNextCommands.SelectAll.Execute(null, host.Canvas);

            Assert.Equal(2, host.Canvas.SelectedCount);
            Assert.Equal(InkCanvasNextMode.Select, host.Canvas.DrawingAttributes.Mode);
        });
    }

    [Fact]
    public void SelectAllCommand_NoStrokes_CannotExecute( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            Assert.False(InkCanvasNextCommands.SelectAll.CanExecute(null, host.Canvas));
        });
    }

    [Fact]
    public void CancelCommand_WithSelectionAndStamp_ClearsBoth( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(200, 100), new Point(300, 100));
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Stamp = StampAction.Clone };

            InkCanvasNextCommands.Cancel.Execute(null, host.Canvas);

            Assert.False(host.Canvas.HasSelection);
            Assert.Equal(StampAction.None, host.Canvas.DrawingAttributes.Stamp);
        });
    }

    [Fact]
    public void DeselectCommand_ClearsSelection( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(200, 100), new Point(300, 100));

            Assert.True(InkCanvasNextCommands.Deselect.CanExecute(null, host.Canvas));

            InkCanvasNextCommands.Deselect.Execute(null, host.Canvas);

            Assert.False(host.Canvas.HasSelection);
            Assert.False(InkCanvasNextCommands.Deselect.CanExecute(null, host.Canvas));
        });
    }
}
