// 对应：LightBoard/MainWindow.Toolbar.cs。
using System.IO;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

using InkCanvasNext;

namespace LightBoard.Tests.Toolbar;

[Collection("Toolbar")]
public class ToolbarStampTests
{
    [Fact]
    public void Clone_NoSelection_StaysUnchecked( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );

            ToolDriver.Toggle(host.Window.CloneButton, true);

            Assert.False(host.Window.CloneButton.IsChecked);
            Assert.Equal(StampAction.None, host.Canvas.DrawingAttributes.Stamp);
        });
    }

    [Fact]
    public void Clone_WithSelection_ActivatesStampAndClearsPaste( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, InkCanvasNextMode.Select);
            var canvas = host.Canvas;
            canvas.Strokes.Add(TestStrokes.MakeStroke( ));
            TestSelection.ForceSelection(canvas, canvas.Strokes);
            Assert.True(canvas.HasSelection);

            ToolDriver.Toggle(host.Window.CloneButton, true);

            Assert.Equal(StampAction.Clone, canvas.DrawingAttributes.Stamp);
            Assert.True(host.Window.CloneButton.IsChecked);
            Assert.False(host.Window.PasteButton.IsChecked);
            ToolbarAssertions.AssertConsistent(host, StampAction.Clone);
        });
    }

    [Fact]
    public void Paste_NoClipboardInk_StaysUnchecked( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            Clipboard.Clear( );

            ToolDriver.Toggle(host.Window.PasteButton, true);

            Assert.False(host.Window.PasteButton.IsChecked);
            Assert.Equal(StampAction.None, host.Canvas.DrawingAttributes.Stamp);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Paste_WithClipboardInk_ActivatesStampAndClearsClone( )
    {
        UiThread.Run(( ) =>
        {
            PutInkOnClipboard( );
            using var host = new MainWindowHost( );

            ToolDriver.Toggle(host.Window.PasteButton, true);

            Assert.Equal(StampAction.Paste, host.Canvas.DrawingAttributes.Stamp);
            Assert.True(host.Window.PasteButton.IsChecked);
            Assert.False(host.Window.CloneButton.IsChecked);
            ToolbarAssertions.AssertConsistent(host, StampAction.Paste);
        });
    }

    [Fact]
    public void ToggleOffActivePasteStamp_ExitsStamp( )
    {
        UiThread.Run(( ) =>
        {
            PutInkOnClipboard( );
            using var host = new MainWindowHost( );
            ToolDriver.Toggle(host.Window.PasteButton, true);
            Assert.Equal(StampAction.Paste, host.Canvas.DrawingAttributes.Stamp);

            ToolDriver.Toggle(host.Window.PasteButton, false);

            Assert.Equal(StampAction.None, host.Canvas.DrawingAttributes.Stamp);
            Assert.False(host.Window.PasteButton.IsChecked);
            Assert.False(host.Window.CloneButton.IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void ToggleOffActiveCloneStamp_ExitsStamp( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ActivateClone(host);

            ToolDriver.Toggle(host.Window.CloneButton, false);

            Assert.Equal(StampAction.None, host.Canvas.DrawingAttributes.Stamp);
            Assert.False(host.Window.CloneButton.IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void CloneStamp_Stamping_KeepsSelectionBarVisible( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            // 未显示的 Window 上 UpdateLayout 不完整，选区工具条的可见性判定需要真实布局
            host.Window.WindowState = WindowState.Normal;
            host.Window.ShowActivated = false;
            host.Window.Show( );
            host.Window.UpdateLayout( );

            ToolEntry.Enter(host, InkCanvasNextMode.Select);
            var origin = CanvasViewport.InitialOffset;
            host.Canvas.Strokes.Add(new Stroke(
                [new StylusPoint(origin.X + 100, origin.Y + 100), new StylusPoint(origin.X + 200, origin.Y + 160)],
                new DrawingAttributes { Color = Colors.Black, Width = 3, Height = 3 }));
            host.Window.UpdateLayout( );
            TestSelection.ForceSelection(host.Canvas, host.Canvas.Strokes);
            host.Window.UpdateLayout( );
            Assert.Equal(Visibility.Visible, host.Window.SelectionBorder.Visibility);

            ToolDriver.Toggle(host.Window.CloneButton, true);
            Assert.Equal(Visibility.Visible, host.Window.SelectionBorder.Visibility);

            host.Canvas.StampCloneAt(new Point(600, 400));

            Assert.Equal(2, host.Canvas.Strokes.Count);
            Assert.True(host.Canvas.HasSelection);
            Assert.Equal(Visibility.Visible, host.Window.SelectionBorder.Visibility);
            Assert.True(host.Window.CloneButton.IsChecked);

            ToolDriver.Toggle(host.Window.CloneButton, false);

            Assert.Equal(StampAction.None, host.Canvas.DrawingAttributes.Stamp);
            Assert.False(host.Canvas.HasSelection);
            Assert.Equal(Visibility.Collapsed, host.Window.SelectionBorder.Visibility);
        });
    }

    [Fact]
    public void Escape_ClearsActiveStamp( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ActivateClone(host);

            ToolDriver.Esc(host.Window);

            Assert.Equal(StampAction.None, host.Canvas.DrawingAttributes.Stamp);
            Assert.False(host.Window.CloneButton.IsChecked);
            Assert.False(host.Window.PasteButton.IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Cut_ClearsStampAndDeletesStrokes( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, InkCanvasNextMode.Select);
            var canvas = host.Canvas;
            canvas.Strokes.Add(TestStrokes.MakeStroke( ));
            TestSelection.ForceSelection(canvas, canvas.Strokes);
            ToolDriver.Toggle(host.Window.CloneButton, true);
            Assert.Equal(StampAction.Clone, canvas.DrawingAttributes.Stamp);

            ToolDriver.Click(host.FindButtonByTag("\uE8C6"));

            Assert.Equal(StampAction.None, canvas.DrawingAttributes.Stamp);
            Assert.Empty(canvas.Strokes);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Theory]
    [InlineData(InkCanvasNextMode.EraseStroke, false)]
    [InlineData(InkCanvasNextMode.Ink, true)]
    public void CloneStamp_EnterTool_ClearsStamp(InkCanvasNextMode target, bool highlighter)
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ActivateClone(host);

            EnterTool(host, target, highlighter);

            Assert.Equal(StampAction.None, host.Canvas.DrawingAttributes.Stamp);
            Assert.False(host.Window.CloneButton.IsChecked);
            Assert.Equal(target, host.Canvas.DrawingAttributes.Mode);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Theory]
    [InlineData(InkCanvasNextMode.EraseStroke, false)]
    [InlineData(InkCanvasNextMode.Ink, true)]
    public void Paste_FromTool_ExitsToInk(InkCanvasNextMode source, bool highlighter)
    {
        UiThread.Run(( ) =>
        {
            PutInkOnClipboard( );
            using var host = new MainWindowHost( );
            EnterTool(host, source, highlighter);
            Assert.Equal(source, host.Canvas.DrawingAttributes.Mode);

            ToolDriver.Toggle(host.Window.PasteButton, true);

            Assert.Equal(StampAction.Paste, host.Canvas.DrawingAttributes.Stamp);
            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.False(host.Window.EraseStrokeRadio.IsChecked);
            Assert.False(host.Window.ShapeBar.RadioOf(ShapeKind.Line).IsChecked);
            Assert.False(host.Window.HighlighterToggle.IsChecked);
            Assert.False(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);
            ToolbarAssertions.AssertConsistent(host, StampAction.Paste);
        });
    }

    [Fact]
    public void Paste_Armed_UnchecksPenRadios( )
    {
        UiThread.Run(( ) =>
        {
            PutInkOnClipboard( );
            using var host = new MainWindowHost( );

            ToolDriver.Toggle(host.Window.PasteButton, true);

            Assert.True(host.ColorRadios.All(r => r.IsChecked == false));
            Assert.False(host.ThicknessSlider.Selected);
            Assert.Equal(StampAction.Paste, host.Canvas.DrawingAttributes.Stamp);
            ToolbarAssertions.AssertConsistent(host, StampAction.Paste);
        });
    }

    private static void ActivateClone(MainWindowHost host)
    {
        ToolEntry.Enter(host, InkCanvasNextMode.Select);
        var canvas = host.Canvas;
        canvas.Strokes.Add(TestStrokes.MakeStroke( ));
        TestSelection.ForceSelection(canvas, canvas.Strokes);
        ToolDriver.Toggle(host.Window.CloneButton, true);
        Assert.Equal(StampAction.Clone, canvas.DrawingAttributes.Stamp);
    }

    // 高亮笔经开关进入，模式仍为 Ink
    private static void EnterTool(MainWindowHost host, InkCanvasNextMode target, bool highlighter)
    {
        if (highlighter)
        {
            ToolDriver.Toggle(host.Window.HighlighterToggle, true);
            return;
        }

        ToolEntry.Enter(host, target);
    }

    private static void PutInkOnClipboard( )
    {
        var strokes = new StrokeCollection { TestStrokes.MakeStroke( ) };
        using var stream = new MemoryStream( );
        strokes.Save(stream, false);
        var data = new DataObject(StrokeCollection.InkSerializedFormat, stream);
        Clipboard.SetDataObject(data, true);
    }
}
