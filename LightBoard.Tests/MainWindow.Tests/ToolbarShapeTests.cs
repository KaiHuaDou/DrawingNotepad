// 对应：LightBoard/Tools/ShapeToolBar.xaml。
using System.Windows.Controls;

using InkCanvasNext;

namespace LightBoard.Tests.Toolbar;

[Collection("Toolbar")]
public class ToolbarShapeTests
{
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
    public void Ink_ShapeRadio_ActivatesShape(ShapeKind shape)
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var radio = ToolEntry.ShapeRadio(host, shape);

            ToolDriver.ClickRadio(host, radio);

            Assert.Equal(InkCanvasNextMode.Shape, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(shape, host.Canvas.DrawingAttributes.ShapeKind);
            Assert.True(radio.IsChecked);

            foreach (var other in OtherShapeRadios(host, shape))
            {
                Assert.False(other.IsChecked);
            }

            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Shape_RaiseAnotherShape_SwitchesKind( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, ShapeKind.Segment);

            ToolDriver.ClickRadio(host, ToolEntry.ShapeRadio(host, ShapeKind.Rectangle));

            Assert.Equal(InkCanvasNextMode.Shape, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(ShapeKind.Rectangle, host.Canvas.DrawingAttributes.ShapeKind);
            Assert.True(host.Window.ShapeBar.RadioOf(ShapeKind.Rectangle).IsChecked);
            Assert.False(host.Window.ShapeBar.RadioOf(ShapeKind.Segment).IsChecked);

            ToolDriver.ClickRadio(host, ToolEntry.ShapeRadio(host, ShapeKind.Circle));

            Assert.Equal(ShapeKind.Circle, host.Canvas.DrawingAttributes.ShapeKind);
            Assert.True(host.Window.ShapeBar.RadioOf(ShapeKind.Circle).IsChecked);
            Assert.False(host.Window.ShapeBar.RadioOf(ShapeKind.Rectangle).IsChecked);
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
    public void ReclickShape_ReturnsToInkAndReactivates(ShapeKind shape)
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, shape);
            Assert.Equal(shape, host.Canvas.DrawingAttributes.ShapeKind);

            var radio = ToolEntry.ShapeRadio(host, shape);

            ToolDriver.ClickRadio(host, radio);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(shape, host.Canvas.DrawingAttributes.ShapeKind);
            ToolbarAssertions.AssertConsistent(host);

            ToolDriver.ClickRadio(host, radio);

            Assert.Equal(InkCanvasNextMode.Shape, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(shape, host.Canvas.DrawingAttributes.ShapeKind);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    // 形状模式下点当前已选中的颜色/粗细即取消形状；点其他选项保持形状（由
    // Shape_ReclickCurrentColor/Thickness_ReturnsToInk 防护，其目标相对默认当前项为非当前）。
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
    public void Shape_ReclickCurrentColor_ReturnsToInk(ShapeKind shape)
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var radio = host.OtherColor;

            // 先点这个色块建立"当前颜色"，再进形状模式
            ToolDriver.ClickRadio(host, radio);
            ToolEntry.Enter(host, shape);
            Assert.Equal(shape, host.Canvas.DrawingAttributes.ShapeKind);

            ToolDriver.ClickRadio(host, radio);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(shape, host.Canvas.DrawingAttributes.ShapeKind);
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
    public void Shape_ReclickCurrentThickness_ReturnsToInk(ShapeKind shape)
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var width = host.CoarsestThickness;

            ToolDriver.PickThickness(host, width);
            ToolEntry.Enter(host, shape);
            Assert.Equal(shape, host.Canvas.DrawingAttributes.ShapeKind);

            ToolDriver.PickThickness(host, width);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(shape, host.Canvas.DrawingAttributes.ShapeKind);
            Assert.Equal(width, host.Canvas.DrawingAttributes.DrawingAttributes.Width);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Theory]
    [InlineData(InkCanvasNextMode.EraseStroke)]
    [InlineData(InkCanvasNextMode.EraseArea)]
    [InlineData(InkCanvasNextMode.Select)]
    public void ToolMode_ShapeRadio_OverridesWithoutGoingInk(InkCanvasNextMode tool)
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, tool);
            Assert.Equal(tool, host.Canvas.DrawingAttributes.Mode);

            ToolDriver.ClickRadio(host, ToolEntry.ShapeRadio(host, ShapeKind.Rectangle));

            Assert.Equal(InkCanvasNextMode.Shape, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(ShapeKind.Rectangle, host.Canvas.DrawingAttributes.ShapeKind);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Shape_EnterTool_Overrides( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, ShapeKind.Rectangle);
            Assert.Equal(InkCanvasNextMode.Shape, host.Canvas.DrawingAttributes.Mode);

            foreach (var tool in new[]
            {
                InkCanvasNextMode.EraseStroke,
                InkCanvasNextMode.EraseArea,
                InkCanvasNextMode.Select,
            })
            {
                ToolEntry.Enter(host, tool);
                Assert.Equal(tool, host.Canvas.DrawingAttributes.Mode);

                // 切到工具只退出形状，形状选择保留
                Assert.Equal(ShapeKind.Rectangle, host.Canvas.DrawingAttributes.ShapeKind);
                ToolbarAssertions.AssertConsistent(host);
            }
        });
    }

    [Fact]
    public void Highlighter_ShapeRadio_ExitsHighlighterEntersShape( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolDriver.Toggle(host.Window.HighlighterToggle, true);
            Assert.True(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);

            ToolDriver.ClickRadio(host, host.Window.ShapeBar.RadioOf(ShapeKind.Rectangle));

            Assert.Equal(InkCanvasNextMode.Shape, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(ShapeKind.Rectangle, host.Canvas.DrawingAttributes.ShapeKind);
            Assert.False(host.Window.HighlighterToggle.IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void SelectWithCloneStamp_ShapeRadio_ClearsStamp( )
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

            ToolDriver.ClickRadio(host, host.Window.ShapeBar.RadioOf(ShapeKind.Rectangle));

            Assert.Equal(InkCanvasNextMode.Shape, canvas.DrawingAttributes.Mode);
            Assert.Equal(ShapeKind.Rectangle, canvas.DrawingAttributes.ShapeKind);
            Assert.Equal(StampAction.None, canvas.DrawingAttributes.Stamp);
            Assert.False(host.Window.SelectionToolbar.CloneButton.IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Shape_DoubleClick_PinsShape( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var radio = host.Window.ShapeBar.RadioOf(ShapeKind.Rectangle);

            ToolDriver.ClickRadio(host, radio);

            Assert.Equal(InkCanvasNextMode.Shape, host.Canvas.DrawingAttributes.Mode);
            Assert.False(host.Window.Tools.ShapeKeep);

            host.Window.Tools.ShapeDoubleClick = true;
            ToolDriver.ClickRadio(host, radio);

            Assert.Equal(InkCanvasNextMode.Shape, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(ShapeKind.Rectangle, host.Canvas.DrawingAttributes.ShapeKind);
            Assert.True(host.Window.Tools.ShapeKeep);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    // 关闭时机只交给再次点击切换按钮或 StaysOpen=False 的外部点击，点选弹框内部与失焦都不收起
    [Theory]
    [InlineData(ShapeKind.DashedLine)]
    [InlineData(ShapeKind.CoordinateSystem)]
    [InlineData(ShapeKind.Ellipse)]
    [InlineData(ShapeKind.Hyperbola)]
    [InlineData(ShapeKind.Cone)]
    [InlineData(ShapeKind.Cylinder)]
    [InlineData(ShapeKind.Cube)]
    [InlineData(ShapeKind.Parabola)]
    public void MoreShapes_PickPopupShape_KeepsToggleCheckedAndActivates(ShapeKind shape)
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var bar = host.Window.ShapeBar;
            Assert.True(bar.MoreShapesToggle.IsEnabled);

            bar.MoreShapesToggle.IsChecked = true;

            ToolDriver.ClickRadio(host, bar.RadioOf(shape));

            Assert.True(bar.MoreShapesToggle.IsChecked);
            Assert.Equal(InkCanvasNextMode.Shape, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(shape, host.Canvas.DrawingAttributes.ShapeKind);
            Assert.True(bar.RadioOf(shape).IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    private static IEnumerable<RadioButton> OtherShapeRadios(MainWindowHost host, ShapeKind shape)
    {
        return Enum.GetValues<ShapeKind>( )
            .Where(kind => kind != shape)
            .Select(kind => ToolEntry.ShapeRadio(host, kind));
    }
}
