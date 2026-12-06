// 对应：LightBoard/MainWindow.Toolbar.cs。
using InkCanvasNext;

namespace LightBoard.Tests.Toolbar;

[Collection("Toolbar")]
public class ToolbarThicknessTests
{
    // 档位集合取自工具栏本身：增删档位或改圆点直径都不会让用例失效
    [Fact]
    public void Ink_ClickEveryThickness_UpdatesPenAndStaysInk( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );

            foreach (var radio in host.ThicknessRadios.ToList( ))
            {
                var width = ToolValue.GetThickness(radio);
                ToolDriver.ClickRadio(host, radio);

                Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
                Assert.Equal(width, host.Canvas.DrawingAttributes.DrawingAttributes.Width);
                Assert.Equal(width, host.Canvas.DrawingAttributes.DrawingAttributes.Height);
                ToolbarAssertions.AssertConsistent(host);
            }
        });
    }

    [Theory]
    [InlineData(InkCanvasNextMode.EraseStroke)]
    [InlineData(InkCanvasNextMode.EraseArea)]
    [InlineData(InkCanvasNextMode.Select)]
    public void ToolMode_ClickThickness_ReturnsToInk(InkCanvasNextMode tool)
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, tool);

            var radio = host.CoarsestThickness;
            ToolDriver.ClickRadio(host, radio);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(ToolValue.GetThickness(radio), host.Canvas.DrawingAttributes.DrawingAttributes.Width);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Theory]
    [InlineData(InkCanvasNextMode.Line)]
    [InlineData(InkCanvasNextMode.Circle)]
    public void Shape_ClickThickness_KeepsShapeAndUpdatesPen(InkCanvasNextMode shape)
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, shape);

            var radio = host.CoarsestThickness;
            ToolDriver.ClickRadio(host, radio);

            Assert.Equal(shape, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(ToolValue.GetThickness(radio), host.Canvas.DrawingAttributes.DrawingAttributes.Width);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Highlighter_ClickThickness_ExitsHighlighterAndAppliesWidth( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolDriver.Toggle(host.Window.HighlighterToggle, true);

            var radio = host.CoarsestThickness;
            ToolDriver.ClickRadio(host, radio);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(ToolValue.GetThickness(radio), host.Canvas.DrawingAttributes.DrawingAttributes.Width);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void SelectWithCloneStamp_ClickThickness_ClearsStampAndReturnsToInk( )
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

            ToolDriver.ClickRadio(host, host.CoarsestThickness);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(StampAction.None, canvas.DrawingAttributes.Stamp);
            Assert.False(host.Window.CloneButton.IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }
}
