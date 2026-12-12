// 对应：LightBoard/ToolSession.Revert.cs。
using System.Windows.Ink;

using InkCanvasNext;

namespace LightBoard.Tests.Toolbar;

[Collection("Toolbar")]
public class ToolbarAutoRevertTests
{
    [Fact]
    public void Shape_CommitOnce_ReturnsToPenWithoutAutoRevert( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            host.Window.Tools.AutoRevert = false;
            ToolEntry.Enter(host, ShapeKind.Rectangle);
            Assert.Equal(InkCanvasNextMode.Shape, host.Canvas.DrawingAttributes.Mode);

            host.Canvas.Strokes.Add(TestStrokes.MakeStroke( ));

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(ShapeKind.Rectangle, host.Canvas.DrawingAttributes.ShapeKind);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Shape_Kept_DoesNotRevertAfterCommit( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, ShapeKind.Arrow);
            host.Window.Tools.ShapeKeep = true;

            host.Canvas.Strokes.Add(TestStrokes.MakeStroke( ));

            Assert.Equal(InkCanvasNextMode.Shape, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(ShapeKind.Arrow, host.Canvas.DrawingAttributes.ShapeKind);
            Assert.True(host.Window.ShapeBar.RadioOf(ShapeKind.Arrow).IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Shape_Keep_ResetsAfterLeavingShape( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, ShapeKind.Circle);
            host.Window.Tools.ShapeKeep = true;

            ToolEntry.Enter(host, InkCanvasNextMode.EraseArea);
            ToolEntry.Enter(host, ShapeKind.Line);

            host.Canvas.Strokes.Add(TestStrokes.MakeStroke( ));

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(ShapeKind.Line, host.Canvas.DrawingAttributes.ShapeKind);
        });
    }

    [Fact]
    public void Highlighter_ReachesCount_ReturnsToPen( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            host.Window.Tools.AutoRevert = true;
            host.Window.Tools.AutoRevertCount = 1;
            ToolDriver.Toggle(host.Window.HighlighterToggle, true);
            Assert.True(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);

            host.Canvas.Strokes.Add(TestStrokes.MakeStroke( ));

            Assert.False(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);
            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Highlighter_NotReached_Stays( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            host.Window.Tools.AutoRevert = true;
            host.Window.Tools.AutoRevertCount = 2;
            ToolDriver.Toggle(host.Window.HighlighterToggle, true);

            host.Canvas.Strokes.Add(TestStrokes.MakeStroke( ));

            Assert.True(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void SecondStroke_Reverts( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            host.Window.Tools.AutoRevert = true;
            host.Window.Tools.AutoRevertCount = 2;
            ToolDriver.Toggle(host.Window.HighlighterToggle, true);

            host.Canvas.Strokes.Add(TestStrokes.MakeStroke( ));
            host.Canvas.Strokes.Add(TestStrokes.MakeStroke( ));

            Assert.False(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);
            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
        });
    }

    [Fact]
    public void ToolSwitch_ResetsCount( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            host.Window.Tools.AutoRevert = true;
            host.Window.Tools.AutoRevertCount = 2;
            ToolDriver.Toggle(host.Window.HighlighterToggle, true);
            host.Canvas.Strokes.Add(TestStrokes.MakeStroke( ));

            ToolEntry.Enter(host, InkCanvasNextMode.EraseArea);
            ToolDriver.Toggle(host.Window.HighlighterToggle, true);
            host.Canvas.Strokes.Add(TestStrokes.MakeStroke( ));

            Assert.True(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);
        });
    }

    [Fact]
    public void Disabled_NeverReverts( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            host.Window.Tools.AutoRevert = false;
            ToolDriver.Toggle(host.Window.HighlighterToggle, true);

            for (var i = 0; i < 3; i++)
            {
                host.Canvas.Strokes.Add(TestStrokes.MakeStroke( ));
            }

            Assert.True(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);
            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
        });
    }

    [Fact]
    public void Selection_ClearedAfterUse_ReturnsToPen( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            host.Window.Tools.AutoRevert = true;
            host.Window.Tools.AutoRevertCount = 1;
            ToolEntry.Enter(host, InkCanvasNextMode.Select);

            var stroke = TestStrokes.MakeStroke( );
            host.Canvas.Strokes.Add(stroke);
            TestSelection.ForceSelection(host.Canvas, [stroke]);
            host.Canvas.DeleteSelected( );

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.False(host.Window.SelectRadio.IsChecked);
        });
    }

    [Fact]
    public void Selection_WithoutUse_DoesNotCount( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            host.Window.Tools.AutoRevert = true;
            host.Window.Tools.AutoRevertCount = 1;

            ToolEntry.Enter(host, InkCanvasNextMode.Select);
            ToolEntry.Enter(host, InkCanvasNextMode.EraseArea);
            ToolEntry.Enter(host, InkCanvasNextMode.Select);

            Assert.Equal(InkCanvasNextMode.Select, host.Canvas.DrawingAttributes.Mode);
            Assert.True(host.Window.SelectRadio.IsChecked);
        });
    }

    [Fact]
    public void Eraser_CountsDown_ThenReverts( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            host.Window.Tools.AutoRevert = true;
            host.Window.Tools.AutoRevertCount = 3;
            host.Window.Tools.ShowRevertCount = true;

            ToolEntry.Enter(host, InkCanvasNextMode.EraseArea);

            Assert.Equal("3", host.Canvas.EraserLabel);

            host.Window.Tools.CountToolOperation( );
            host.Window.Tools.CountToolOperation( );

            Assert.Equal("1", host.Canvas.EraserLabel);
            Assert.Equal(InkCanvasNextMode.EraseArea, host.Canvas.DrawingAttributes.Mode);

            host.Window.Tools.CountToolOperation( );

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Null(host.Canvas.EraserLabel);
        });
    }

    [Fact]
    public void Count_HiddenForOtherTools( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            host.Window.Tools.AutoRevert = true;
            host.Window.Tools.AutoRevertCount = 3;
            host.Window.Tools.ShowRevertCount = true;

            ToolEntry.Enter(host, InkCanvasNextMode.EraseArea);
            Assert.Equal("3", host.Canvas.EraserLabel);

            ToolEntry.Enter(host, InkCanvasNextMode.Select);

            Assert.Null(host.Canvas.EraserLabel);
        });
    }

    [Fact]
    public void Count_HiddenWhenShowDisabled( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            host.Window.Tools.AutoRevert = true;
            host.Window.Tools.AutoRevertCount = 2;
            host.Window.Tools.ShowRevertCount = false;

            ToolEntry.Enter(host, InkCanvasNextMode.EraseArea);

            Assert.Null(host.Canvas.EraserLabel);

            host.Window.Tools.CountToolOperation( );
            host.Window.Tools.CountToolOperation( );

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
        });
    }
}
