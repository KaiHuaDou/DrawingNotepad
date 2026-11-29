// 对应：LightBoard/MainWindow.Pages.cs。
using InkCanvasNext;

namespace LightBoard.Tests.Toolbar;

[Collection("Toolbar")]
public class MainWindowPagesTests
{
    [Fact]
    public void PageSwitch_WithCloneStamp_ClearsStampButton( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ActivateClone(host);

            BoardState.NewPage( );

            Assert.Equal(StampAction.None, host.Canvas.DrawingAttributes.Stamp);
            Assert.False(host.Window.CloneButton.IsChecked);
            Assert.False(host.Window.PasteButton.IsChecked);
            ToolbarAssertions.AssertConsistent(host);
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
}
