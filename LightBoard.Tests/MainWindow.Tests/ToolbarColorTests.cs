// 对应：LightBoard/MainWindow.Toolbar.cs。
using InkCanvasNext;

namespace LightBoard.Tests.Toolbar;

[Collection("Toolbar")]
public class ToolbarColorTests
{
    // 色板取自工具栏本身：换色、调序都不会让用例失效
    [Fact]
    public void Ink_ClickEveryColor_UpdatesPenAndStaysInk( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );

            foreach (var radio in host.ColorRadios.ToList( ))
            {
                var color = MainWindowHost.ColorOf(radio);
                ToolDriver.ClickRadio(host, radio);

                Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
                Assert.Equal(color, host.Canvas.DrawingAttributes.DrawingAttributes.Color);
                ToolbarAssertions.AssertConsistent(host);
            }
        });
    }

    [Theory]
    [InlineData(InkCanvasNextMode.EraseStroke)]
    [InlineData(InkCanvasNextMode.EraseArea)]
    [InlineData(InkCanvasNextMode.Select)]
    public void ToolMode_ClickColor_ReturnsToInk(InkCanvasNextMode tool)
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, tool);
            Assert.Equal(tool, host.Canvas.DrawingAttributes.Mode);

            var radio = host.OtherColor;
            ToolDriver.ClickRadio(host, radio);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(MainWindowHost.ColorOf(radio), host.Canvas.DrawingAttributes.DrawingAttributes.Color);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Theory]
    [InlineData(ShapeKind.Segment)]
    [InlineData(ShapeKind.Arrow)]
    [InlineData(ShapeKind.Rectangle)]
    [InlineData(ShapeKind.Circle)]
    [InlineData(ShapeKind.DashedLine)]
    [InlineData(ShapeKind.CoordinateSystem)]
    [InlineData(ShapeKind.Ellipse)]
    [InlineData(ShapeKind.Hyperbola)]
    [InlineData(ShapeKind.Cone)]
    [InlineData(ShapeKind.Cylinder)]
    [InlineData(ShapeKind.Cube)]
    [InlineData(ShapeKind.Ray)]
    [InlineData(ShapeKind.Line)]
    [InlineData(ShapeKind.Parabola)]
    public void Shape_ClickColor_KeepsShapeAndUpdatesPen(ShapeKind shape)
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, shape);

            var radio = host.OtherColor;
            ToolDriver.ClickRadio(host, radio);

            Assert.Equal(InkCanvasNextMode.Shape, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(shape, host.Canvas.DrawingAttributes.ShapeKind);
            Assert.Equal(MainWindowHost.ColorOf(radio), host.Canvas.DrawingAttributes.DrawingAttributes.Color);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Highlighter_ClickColor_ExitsHighlighterAndAppliesColor( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolDriver.Toggle(host.Window.HighlighterToggle, true);
            Assert.True(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);

            var radio = host.OtherColor;
            ToolDriver.ClickRadio(host, radio);

            Assert.False(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);
            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(MainWindowHost.ColorOf(radio), host.Canvas.DrawingAttributes.DrawingAttributes.Color);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void SelectWithCloneStamp_ClickColor_ClearsStampAndReturnsToInk( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, InkCanvasNextMode.Select);
            var canvas = host.Canvas;
            canvas.Strokes.Add(TestStrokes.MakeStroke( ));
            TestSelection.ForceSelection(canvas, canvas.Strokes);
            ToolDriver.Toggle(host.Window.SelectionToolbar.CloneButton, true);
            Assert.Equal(StampAction.Clone, canvas.DrawingAttributes.Stamp);

            ToolDriver.ClickRadio(host, host.OtherColor);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(StampAction.None, canvas.DrawingAttributes.Stamp);
            Assert.False(host.Window.SelectionToolbar.CloneButton.IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }
}
