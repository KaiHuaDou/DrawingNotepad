// 对应：LightBoard/MainWindow.Tools.cs。
using InkCanvasNext;

namespace LightBoard.Tests.Toolbar;

[Collection("Toolbar")]
public class ToolbarThicknessTests
{
    // 档位范围与步长取自滑动条本身：改范围或步长都不会让用例失效
    [Fact]
    public void Ink_PickEveryThickness_UpdatesPenAndStaysInk( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var slider = host.ThicknessSlider;

            for (var width = slider.Minimum; width <= slider.Maximum; width += slider.Step)
            {
                ToolDriver.PickThickness(host, width);

                Assert.Equal(width, slider.Value);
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
    public void ToolMode_PickThickness_ReturnsToInk(InkCanvasNextMode tool)
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, tool);

            var width = host.CoarsestThickness;
            ToolDriver.PickThickness(host, width);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(width, host.Canvas.DrawingAttributes.DrawingAttributes.Width);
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
    public void Shape_PickThickness_KeepsShapeAndUpdatesPen(ShapeKind shape)
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, shape);

            var width = host.CoarsestThickness;
            ToolDriver.PickThickness(host, width);

            Assert.Equal(InkCanvasNextMode.Shape, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(shape, host.Canvas.DrawingAttributes.ShapeKind);
            Assert.Equal(width, host.Canvas.DrawingAttributes.DrawingAttributes.Width);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Highlighter_PickThickness_ExitsHighlighterAndAppliesWidth( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolDriver.Toggle(host.Window.HighlighterToggle, true);

            var width = host.CoarsestThickness;
            ToolDriver.PickThickness(host, width);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(width, host.Canvas.DrawingAttributes.DrawingAttributes.Width);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void SelectWithCloneStamp_PickThickness_ClearsStampAndReturnsToInk( )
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

            ToolDriver.PickThickness(host, host.CoarsestThickness);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(StampAction.None, canvas.DrawingAttributes.Stamp);
            Assert.False(host.Window.SelectionToolbar.CloneButton.IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Value_Fraction_SnapsToNearestStep( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var slider = host.ThicknessSlider;

            ToolDriver.PickThickness(host, slider.Minimum + slider.Step * 2.4);

            Assert.Equal(slider.Minimum + slider.Step * 2, slider.Value);
            Assert.Equal(slider.Minimum + slider.Step * 2, host.Canvas.DrawingAttributes.DrawingAttributes.Width);
        });
    }

    [Fact]
    public void Step_Changed_SnapsLaterPick( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var slider = host.ThicknessSlider;
            slider.Step = 5;

            ToolDriver.PickThickness(host, slider.Minimum + 7);

            Assert.Equal(slider.Minimum + 5, slider.Value);
            Assert.Equal(slider.Minimum + 5, host.Canvas.DrawingAttributes.DrawingAttributes.Width);
        });
    }

    [Fact]
    public void Value_SecondPick_AppliesNewValue( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var slider = host.ThicknessSlider;

            slider.DragTo(slider.Minimum);
            slider.ReleaseDrag( );
            Assert.Equal(slider.Minimum, slider.Value);

            slider.DragTo(slider.Minimum + slider.Step);
            slider.ReleaseDrag( );
            Assert.Equal(slider.Minimum + slider.Step, host.Canvas.DrawingAttributes.DrawingAttributes.Width);
            Assert.Equal(slider.Minimum + slider.Step, slider.Value);
        });
    }

    [Fact]
    public void Drag_Midway_KeepsPenUntilRelease( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var slider = host.ThicknessSlider;
            var original = slider.Value;

            slider.DragTo(slider.Minimum + slider.Step * 3.3);

            Assert.Equal(original, slider.Value);
            Assert.Equal(original, host.Canvas.DrawingAttributes.DrawingAttributes.Width);

            slider.ReleaseDrag( );

            Assert.Equal(slider.Minimum + slider.Step * 3, slider.Value);
            Assert.Equal(slider.Minimum + slider.Step * 3, host.Canvas.DrawingAttributes.DrawingAttributes.Width);
            ToolbarAssertions.AssertConsistent(host);
        });
    }
}
