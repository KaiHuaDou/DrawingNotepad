// 对应：LightBoard/MainWindow.Pages.cs。
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

using InkCanvasNext;

namespace LightBoard.Tests.Toolbar;

// 缩略图列是否可见依赖真实布局，窗口必须实际显示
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

    [Theory]
    [InlineData(7)]
    [InlineData(11)]
    public void Expand_OffscreenCurrentPage_ScrollsSelectionIntoView(int target)
    {
        UiThread.Run(( ) =>
        {
            using var host = CreateVisibleHost(out var window);
            FillPages(12);
            BoardState.SwitchPage(target);

            Outline(window.AllPageToggle);
            Settle(window);

            Assert.Equal(target, window.PagePreviewsBox.SelectedIndex);
            AssertSelectionVisible(window);
        });
    }

    [Fact]
    public void SwitchPage_WhileListOpen_KeepsSelectionVisible( )
    {
        UiThread.Run(( ) =>
        {
            using var host = CreateVisibleHost(out var window);
            var box = window.PagePreviewsBox;
            FillPages(12);
            BoardState.SwitchPage(0);

            Outline(window.AllPageToggle);
            Settle(window);

            box.SelectedIndex = 11;
            Settle(window);
            AssertSelectionVisible(window);

            box.SelectedIndex = 0;
            Settle(window);
            AssertSelectionVisible(window);
        });
    }

    [Fact]
    public void PreviewItem_ShowsPageImage( )
    {
        UiThread.Run(( ) =>
        {
            using var host = CreateVisibleHost(out var window);
            Outline(window.AllPageToggle);
            Settle(window);

            var box = window.PagePreviewsBox;
            var container = box.ItemContainerGenerator.ContainerFromItem(box.SelectedItem) as ListViewItem;

            Assert.NotNull(container);
            Assert.True(FindImage(container) is { Source: not null }, "列表项里没有页面图像");
        });
    }

    private static Image? FindImage(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);

            if (child is Image image)
            {
                return image;
            }

            if (FindImage(child) is { } found)
            {
                return found;
            }
        }

        return null;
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

    private static MainWindowHost CreateVisibleHost(out MainWindow window)
    {
        var host = new MainWindowHost( );
        window = host.Window;
        // Maximized 与 ShowActivated=false 不能组合 Show;用声明尺寸 1920×1080 布局，断言全用动态 Actual 值
        window.WindowState = WindowState.Normal;
        window.ShowActivated = false;
        window.Show( );
        window.UpdateLayout( );
        return host;
    }

    // 缩略图列要高于列表可视高度，滚动才有意义
    private static void FillPages(int count)
    {
        while (BoardState.Pages.Count < count)
        {
            BoardState.NewPage( );
        }
    }

    private static void Outline(ToggleButton toggle)
    {
        toggle.IsChecked = true;
        toggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
    }

    private static void Settle(MainWindow window)
    {
        window.UpdateLayout( );
        UiThread.Pump(TimeSpan.FromMilliseconds(500));
        window.UpdateLayout( );
    }

    private static void AssertSelectionVisible(MainWindow window)
    {
        var box = window.PagePreviewsBox;
        var container = box.ItemContainerGenerator.ContainerFromItem(box.SelectedItem) as ListViewItem;

        Assert.NotNull(container);

        var bounds = container.TransformToAncestor(box).TransformBounds(new Rect(container.RenderSize));
        Assert.True(
            bounds.Top >= -1 && bounds.Bottom <= box.ActualHeight + 1,
            $"第 {box.SelectedIndex + 1} 页缩略图在 {bounds.Top:0.#}~{bounds.Bottom:0.#}，列表可视范围 0~{box.ActualHeight:0.#}");
    }
}
