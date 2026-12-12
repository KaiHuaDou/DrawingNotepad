using System.Windows.Ink;

using InkCanvasNext;

namespace LightBoard.Tests.Toolbar;

/// <summary>
/// 工具状态不变量：工具值、画布属性与全部控件勾选必须一致
/// </summary>
internal static class ToolbarAssertions
{
    /// <summary>stamp 非空时跳过印章清理断言（供印章激活态用例使用）</summary>
    public static void AssertConsistent(MainWindowHost host, StampAction? stamp = null)
    {
        var window = host.Window;
        var canvas = host.Canvas;
        var tool = canvas.DrawingAttributes;
        var attrs = tool.DrawingAttributes;

        if (attrs.IsHighlighter)
        {
            Assert.True(window.HighlighterToggle.IsChecked);
            Assert.Equal(InkCanvasNextMode.Ink, tool.Mode);
            Assert.Equal(ToolSession.HighlighterColor, attrs.Color);
            Assert.Equal(ToolSession.HighlighterWidth, attrs.Width);
            Assert.Equal(ToolSession.HighlighterWidth, attrs.Height);
            Assert.True(attrs.IsHighlighter);
            Assert.Equal(StylusTip.Ellipse, attrs.StylusTip);
            Assert.True(attrs.IgnorePressure);
            AssertToolbarRadiosUnchecked(host);
            Assert.False(window.LaserPenToggle.IsChecked);
        }
        else
        {
            Assert.False(window.HighlighterToggle.IsChecked);
            Assert.False(attrs.IsHighlighter);
            Assert.Equal(StylusTip.Ellipse, attrs.StylusTip);
            Assert.Equal(tool.Mode == InkCanvasNextMode.Laser, attrs.IgnorePressure);

            // 印章激活期间画笔单选与工具模式同样不勾选
            if (IsToolMode(tool.Mode) || stamp is not null and not StampAction.None)
            {
                Assert.True(host.ColorRadios.All(r => r.IsChecked == false));
                Assert.False(host.ThicknessSlider.Selected);
            }
            else
            {
                var colorRadio = Assert.Single(host.ColorRadios, r => r.IsChecked == true);
                Assert.Equal(MainWindowHost.ColorOf(colorRadio), attrs.Color);
                Assert.True(host.ThicknessSlider.Selected);
                Assert.Equal(host.ThicknessSlider.Value, attrs.Width);
                Assert.Equal(host.ThicknessSlider.Value, attrs.Height);
            }

            var shape = tool.Mode == InkCanvasNextMode.Shape;
            Assert.Equal(shape && tool.ShapeKind == ShapeKind.Line, window.ShapeBar.RadioOf(ShapeKind.Line).IsChecked == true);
            Assert.Equal(shape && tool.ShapeKind == ShapeKind.Arrow, window.ShapeBar.RadioOf(ShapeKind.Arrow).IsChecked == true);
            Assert.Equal(shape && tool.ShapeKind == ShapeKind.Rectangle, window.ShapeBar.RadioOf(ShapeKind.Rectangle).IsChecked == true);
            Assert.Equal(shape && tool.ShapeKind == ShapeKind.Circle, window.ShapeBar.RadioOf(ShapeKind.Circle).IsChecked == true);
            Assert.Equal(tool.Mode == InkCanvasNextMode.EraseStroke, window.EraseStrokeRadio.IsChecked == true);
            Assert.Equal(tool.Mode == InkCanvasNextMode.EraseArea, window.EraseAreaRadio.IsChecked == true);
            Assert.Equal(tool.Mode == InkCanvasNextMode.Select, window.SelectRadio.IsChecked == true);
            Assert.Equal(tool.Mode == InkCanvasNextMode.Laser, window.LaserPenToggle.IsChecked == true);
        }

        if (stamp is null)
        {
            Assert.Equal(StampAction.None, tool.Stamp);
            Assert.False(window.CloneButton.IsChecked);
            Assert.False(window.PasteButton.IsChecked);
        }
    }

    private static bool IsToolMode(InkCanvasNextMode mode)
    {
        return mode is InkCanvasNextMode.EraseStroke or InkCanvasNextMode.EraseArea or InkCanvasNextMode.Select or InkCanvasNextMode.Laser;
    }

    private static void AssertToolbarRadiosUnchecked(MainWindowHost host)
    {
        Assert.True(host.ColorRadios.All(r => r.IsChecked == false));
        Assert.False(host.Window.ThicknessSlider.Selected);
        Assert.False(host.Window.EraseStrokeRadio.IsChecked);
        Assert.False(host.Window.EraseAreaRadio.IsChecked);
        Assert.False(host.Window.SelectRadio.IsChecked);
        Assert.False(host.Window.ShapeBar.RadioOf(ShapeKind.Line).IsChecked);
        Assert.False(host.Window.ShapeBar.RadioOf(ShapeKind.Arrow).IsChecked);
        Assert.False(host.Window.ShapeBar.RadioOf(ShapeKind.Rectangle).IsChecked);
        Assert.False(host.Window.ShapeBar.RadioOf(ShapeKind.Circle).IsChecked);
    }
}
