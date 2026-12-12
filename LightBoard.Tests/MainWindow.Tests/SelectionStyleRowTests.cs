// 对应：LightBoard/MainWindow.Tools.cs。
using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

using InkCanvasNext;

namespace LightBoard.Tests.Toolbar;

/// <summary>选区工具条第二行：展开收起、点选改选中笔画、勾选与选区一致</summary>
[Collection("Toolbar")]
public class SelectionStyleRowTests
{
    [Fact]
    public void Toggle_OpensSecondRow( )
    {
        UiThread.Run(( ) =>
        {
            using var host = CreateHost(selectBoth: false, out _, out _);
            var border = host.Window.SelectionBorder;
            var before = border.DesiredSize;

            ToolDriver.Toggle(host.Window.SelectionStyleToggle, true);
            host.Window.UpdateLayout( );

            Assert.Equal(Visibility.Visible, host.Window.SelectionStyleRow.Visibility);
            Assert.True(border.DesiredSize.Height > before.Height);

            var offset = Assert.IsType<TranslateTransform>(border.RenderTransform);
            var bounds = host.Canvas.GetSelectionScreenBounds((UIElement) border.Parent);
            Assert.NotNull(bounds);
            Assert.Equal(bounds.Value.Left, offset.X, 1);
            Assert.Equal(bounds.Value.Bottom + InkCanvasNext.InkCanvasNext.SelectionToolbarGap, offset.Y, 1);
        });
    }

    [Fact]
    public void Toggle_Twice_ClosesSecondRow( )
    {
        UiThread.Run(( ) =>
        {
            using var host = CreateHost(selectBoth: false, out _, out _);
            var border = host.Window.SelectionBorder;
            var offset = Assert.IsType<TranslateTransform>(border.RenderTransform);
            var height = border.DesiredSize.Height;
            var x = offset.X;
            var y = offset.Y;

            ToolDriver.Toggle(host.Window.SelectionStyleToggle, true);
            host.Window.UpdateLayout( );
            ToolDriver.Toggle(host.Window.SelectionStyleToggle, false);
            host.Window.UpdateLayout( );

            Assert.Equal(Visibility.Collapsed, host.Window.SelectionStyleRow.Visibility);
            Assert.Equal(height, border.DesiredSize.Height, 1);
            Assert.Equal(x, offset.X, 1);
            Assert.Equal(y, offset.Y, 1);
        });
    }

    [Fact]
    public void Color_Click_RecolorsSelection( )
    {
        UiThread.Run(( ) =>
        {
            using var host = CreateHost(selectBoth: false, out var selected, out var other);
            var original = selected.DrawingAttributes.Color;
            var radio = host.SelectionColorRadios[0];

            radio.IsChecked = true;
            ToolDriver.ClickRadio(host, radio);

            Assert.Equal(MainWindowHost.ColorOf(radio), selected.DrawingAttributes.Color);
            Assert.Equal(Colors.Black, other.DrawingAttributes.Color);

            host.Canvas.Undo( );
            Assert.Equal(original, selected.DrawingAttributes.Color);
        });
    }

    [Fact]
    public void Thickness_Drag_ChangesSelection( )
    {
        UiThread.Run(( ) =>
        {
            using var host = CreateHost(selectBoth: false, out var selected, out var other);
            var original = selected.DrawingAttributes.Width;
            var slider = host.SelectionThicknessSlider;
            var width = slider.Minimum;

            ToolDriver.PickThickness(slider, width);

            Assert.Equal(width, selected.DrawingAttributes.Width);
            Assert.Equal(width, selected.DrawingAttributes.Height);
            Assert.Equal(original, other.DrawingAttributes.Width);
        });
    }

    [Fact]
    public void Selection_SyncsChecks( )
    {
        UiThread.Run(( ) =>
        {
            using var host = CreateHost(selectBoth: false, out var selected, out _);

            var color = Assert.Single(host.SelectionColorRadios, r => r.IsChecked == true);
            Assert.Equal(selected.DrawingAttributes.Color, MainWindowHost.ColorOf(color));

            var slider = host.SelectionThicknessSlider;
            Assert.True(slider.Selected);
            Assert.Equal(selected.DrawingAttributes.Width, slider.Value);
        });
    }

    [Fact]
    public void MixedSelection_UnchecksColorSwatches( )
    {
        UiThread.Run(( ) =>
        {
            using var host = CreateHost(selectBoth: true, out _, out _);
            Assert.Equal(2, host.Canvas.SelectedCount);

            Assert.All(host.SelectionColorRadios, r => Assert.False(r.IsChecked == true));
        });
    }

    [Fact]
    public void MixedThickness_Pick_MarksSlider( )
    {
        UiThread.Run(( ) =>
        {
            using var host = CreateHost(selectBoth: true, out var selected, out var other, otherWidth: 3);
            var slider = host.SelectionThicknessSlider;

            // 粗细不一致时没有可标出的档位
            Assert.False(slider.Selected);

            var width = slider.Maximum - slider.Step;
            ToolDriver.PickThickness(slider, width);

            // 改完粗细选区已一致，滑动条重新标出档位
            Assert.True(slider.Selected);
            Assert.Equal(width, selected.DrawingAttributes.Width);
            Assert.Equal(width, other.DrawingAttributes.Width);
        });
    }

    [Fact]
    public void Color_Click_KeepsToolAndSelection( )
    {
        UiThread.Run(( ) =>
        {
            using var host = CreateHost(selectBoth: false, out _, out _);
            var radio = host.SelectionColorRadios[0];

            radio.IsChecked = true;
            ToolDriver.ClickRadio(host, radio);

            // 改色不动工具设置：仍在选择工具、仍有选区、主工具栏画笔单选保持未勾
            Assert.Equal(InkCanvasNextMode.Select, host.Canvas.DrawingAttributes.Mode);
            Assert.True(host.Canvas.HasSelection);
            Assert.Equal(Visibility.Visible, host.Window.SelectionBorder.Visibility);
            Assert.All(host.ColorRadios, r => Assert.False(r.IsChecked == true));
        });
    }

    [Fact]
    public void Swatches_UseContrastCheckBrush( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );

            foreach (var radio in host.SelectionColorRadios)
            {
                var color = MainWindowHost.ColorOf(radio);
                Assert.Equal(ColorPalette.CheckBrush(color).Color, ((SolidColorBrush) radio.Foreground).Color);
            }
        });
    }

    // 选区的目标颜色与粗细都取自工具条自身的档位：色值或档位调整不会让用例失效
    private static MainWindowHost CreateHost(bool selectBoth, out Stroke selected, out Stroke other, double? otherWidth = null)
    {
        var host = new MainWindowHost( );

        // 未显示的窗口上布局不完整，坐标换算需要真实布局
        host.Window.WindowState = WindowState.Normal;
        host.Window.ShowActivated = false;
        host.Window.Show( );
        host.Window.UpdateLayout( );

        ToolEntry.Enter(host, InkCanvasNextMode.Select);

        var color = MainWindowHost.ColorOf(host.SelectionColorRadios[^1]);
        var width = host.SelectionThicknessSlider.Maximum;

        var origin = CanvasViewport.InitialOffset;
        selected = new Stroke(
            [new StylusPoint(origin.X + 100, origin.Y + 100), new StylusPoint(origin.X + 200, origin.Y + 160)],
            new DrawingAttributes { Color = color, Width = width, Height = width });
        other = new Stroke(
            [new StylusPoint(origin.X + 400, origin.Y + 400), new StylusPoint(origin.X + 460, origin.Y + 440)],
            new DrawingAttributes { Color = Colors.Black, Width = otherWidth ?? width, Height = otherWidth ?? width });

        host.Canvas.Strokes.Add(selected);
        host.Canvas.Strokes.Add(other);
        host.Window.UpdateLayout( );

        // 已有选区时套索起点会落在角手柄的命中半径内，改为缩放而非重选
        TestSelection.ForceSelection(
            host.Canvas,
            selectBoth ? host.Canvas.Strokes : [with([selected])]);
        host.Window.UpdateLayout( );

        return host;
    }
}
