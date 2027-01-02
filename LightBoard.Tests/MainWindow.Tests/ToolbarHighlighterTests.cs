// 对应：LightBoard/MainWindow.Toolbar.cs。
using System.Windows.Ink;

using InkCanvasNext;

namespace LightBoard.Tests.Toolbar;

[Collection("Toolbar")]
public class ToolbarHighlighterTests
{
    [Fact]
    public void Ink_EnterHighlighter_AppliesHighlighterProfile( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );

            ToolDriver.Toggle(host.Window.HighlighterToggle, true);

            Assert.True(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);
            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(ToolSession.HighlighterColor, host.Canvas.DrawingAttributes.DrawingAttributes.Color);
            Assert.True(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);
            Assert.Equal(StylusTip.Ellipse, host.Canvas.DrawingAttributes.DrawingAttributes.StylusTip);
            Assert.True(host.Canvas.DrawingAttributes.DrawingAttributes.IgnorePressure);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Ink_EnterExitHighlighter_RestoresPenAndRadios( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var color = host.OtherColor;
            var thickness = host.CoarsestThickness;
            ToolDriver.ClickRadio(host, color);
            ToolDriver.PickThickness(host, thickness);

            ToolDriver.Toggle(host.Window.HighlighterToggle, true);
            Assert.True(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);
            ToolDriver.Toggle(host.Window.HighlighterToggle, false);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(MainWindowHost.ColorOf(color), host.Canvas.DrawingAttributes.DrawingAttributes.Color);
            Assert.Equal(thickness, host.Canvas.DrawingAttributes.DrawingAttributes.Width);
            Assert.False(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);
            Assert.False(host.Window.HighlighterToggle.IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Theory]
    [InlineData(InkCanvasNextMode.EraseStroke)]
    [InlineData(InkCanvasNextMode.EraseArea)]
    [InlineData(InkCanvasNextMode.Select)]
    public void Tool_EnterExitHighlighter_FallsBackToInk(InkCanvasNextMode tool)
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, tool);

            ToolDriver.Toggle(host.Window.HighlighterToggle, true);
            Assert.True(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);
            ToolDriver.Toggle(host.Window.HighlighterToggle, false);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.False(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);
            Assert.False(host.Window.ShapeBar.RadioOf(ShapeKind.Segment).IsChecked);
            Assert.False(host.Window.ShapeBar.RadioOf(ShapeKind.Rectangle).IsChecked);
            Assert.False(host.Window.ShapeBar.RadioOf(ShapeKind.Circle).IsChecked);
            Assert.False(host.Window.EraseStrokeRadio.IsChecked);
            Assert.False(host.Window.EraseAreaRadio.IsChecked);
            Assert.False(host.Window.SelectRadio.IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Theory]
    [InlineData(ShapeKind.Segment)]
    [InlineData(ShapeKind.Ray)]
    [InlineData(ShapeKind.Line)]
    [InlineData(ShapeKind.Arrow)]
    [InlineData(ShapeKind.Rectangle)]
    [InlineData(ShapeKind.Circle)]
    public void Shape_EnterExitHighlighter_FallsBackToInk(ShapeKind shape)
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, shape);

            ToolDriver.Toggle(host.Window.HighlighterToggle, true);
            Assert.True(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);
            ToolDriver.Toggle(host.Window.HighlighterToggle, false);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(shape, host.Canvas.DrawingAttributes.ShapeKind);
            Assert.False(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);
            Assert.False(host.Window.ShapeBar.RadioOf(ShapeKind.Segment).IsChecked);
            Assert.False(host.Window.ShapeBar.RadioOf(ShapeKind.Rectangle).IsChecked);
            Assert.False(host.Window.ShapeBar.RadioOf(ShapeKind.Circle).IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Tool_EnterHighlighter_ThenThickness_AppliesWidthAndReturnsToInk( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, InkCanvasNextMode.Select);

            ToolDriver.Toggle(host.Window.HighlighterToggle, true);
            var width = host.CoarsestThickness;
            ToolDriver.PickThickness(host, width);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(width, host.Canvas.DrawingAttributes.DrawingAttributes.Width);
            Assert.False(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);
            ToolbarAssertions.AssertConsistent(host);
        });
    }
}
