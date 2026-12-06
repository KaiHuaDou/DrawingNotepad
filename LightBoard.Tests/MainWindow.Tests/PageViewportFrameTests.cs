// 对应：LightBoard/MainWindow.PageViewport.cs。
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

using InkCanvasNext;

namespace LightBoard.Tests.Toolbar;

/// <summary>缩略图视口框的显示、拖动与画布同步</summary>
[Collection("Toolbar")]
public class PageViewportFrameTests
{
    private const string FrameName = "ViewportFrame";
    private const string BoxName = "ViewportBox";

    [Fact]
    public void SelectedPage_ShowsFrame( )
    {
        UiThread.Run(( ) =>
        {
            using var host = CreateVisibleHost(out var window);
            var page = Prepare(window);

            var frame = FindFrame(window, page);

            Assert.Equal(Visibility.Visible, frame.Visibility);
            Assert.Equal(Visibility.Visible, FindBox(window, page).Visibility);
            Assert.Equal(page.ViewportWidth, frame.Width, 3);
            Assert.Equal(page.ViewportHeight, frame.Height, 3);
        });
    }

    [Fact]
    public void SwitchPage_HidesFrameOnPreviousPage( )
    {
        UiThread.Run(( ) =>
        {
            using var host = CreateVisibleHost(out var window);
            var first = Prepare(window);

            BoardState.NewPage( );
            window.UpdateLayout( );

            var second = BoardState.CurrentPage;

            Assert.Equal(Visibility.Collapsed, FindFrame(window, first).Visibility);
            Assert.False(second.HasViewportRect);
            Assert.Equal(Visibility.Visible, FindFrame(window, second).Visibility);
            Assert.Equal(Visibility.Collapsed, FindBox(window, second).Visibility);
        });
    }

    [Fact]
    public void DragFrame_MovesCanvasOffset( )
    {
        UiThread.Run(( ) =>
        {
            using var host = CreateVisibleHost(out var window);
            var page = Prepare(window);
            window.CanvasNext.CurrentView = new View(1, 1000, 800);
            window.SyncCurrentPageViewport( );
            SetPreview(page, new PreviewFit(0.15, 0, 0));

            window.BeginViewportDrag(new Point(100, 100));
            window.DragViewport(new Point(130, 100));
            window.EndViewportDrag( );

            // 30 DIP 的指针位移按 View.Scale / Fit.Scale 放大到视口偏移
            Assert.Equal(1200, window.CanvasNext.OffsetX, 3);
            Assert.Equal(800, window.CanvasNext.OffsetY, 3);
        });
    }

    [Fact]
    public void DragFrame_OffContent_KeepsContainerVisible( )
    {
        UiThread.Run(( ) =>
        {
            using var host = CreateVisibleHost(out var window);
            var page = Prepare(window);
            window.CanvasNext.CurrentView = new View(1, 1000, 800);
            window.SyncCurrentPageViewport( );
            SetPreview(page, new PreviewFit(0.15, 0, 0));

            window.BeginViewportDrag(new Point(100, 100));
            window.DragViewport(new Point(1100, 100));
            window.SyncCurrentPageViewport( );

            // 视口被拖出缩略图内容：框本身隐藏，容器仍可见，捕获与拖动不中断
            Assert.False(page.HasViewportRect);
            Assert.Equal(Visibility.Visible, FindFrame(window, page).Visibility);
            Assert.Equal(Visibility.Collapsed, FindBox(window, page).Visibility);

            window.EndViewportDrag( );
        });
    }

    [Fact]
    public void WindowResize_UpdatesPageViewportSize( )
    {
        UiThread.Run(( ) =>
        {
            using var host = CreateVisibleHost(out var window);
            var page = Prepare(window);
            var before = page.ViewportSize;

            window.Width = window.ActualWidth - 200;
            window.UpdateLayout( );

            Assert.Equal(window.CanvasNext.ViewportSize, page.ViewportSize);
            Assert.True(page.ViewportSize.Width < before.Width);
        });
    }

    [Fact]
    public void ContentShift_KeepsFrameOnSameContent( )
    {
        UiThread.Run(( ) =>
        {
            using var host = CreateVisibleHost(out var window);
            var page = Prepare(window);
            window.CanvasNext.CurrentView = new View(1, 1000, 800);
            window.SyncCurrentPageViewport( );
            SetPreview(page, new PreviewFit(0.15, 6, 0));
            var before = page.ViewportRect;

            window.CanvasNext.Strokes.Add(new Stroke(
            [
                new StylusPoint(-300, -200),
                new StylusPoint(-100, -50),
            ], new DrawingAttributes( )));
            window.SyncCurrentPageViewport( );

            Assert.False(before.IsEmpty);
            Assert.Equal(before.X, page.ViewportRect.X, 3);
            Assert.Equal(before.Y, page.ViewportRect.Y, 3);
        });
    }

    private static Page Prepare(MainWindow window)
    {
        Outline(window);
        UiThread.Pump(TimeSpan.FromMilliseconds(400));
        window.UpdateLayout( );

        var page = BoardState.CurrentPage;
        page.Scale = 1;
        page.OffsetX = 0;
        page.OffsetY = 0;
        SetPreview(page, new PreviewFit(0.15, 6, 0));
        return page;
    }

    private static void SetPreview(Page page, PreviewFit fit)
    {
        page.Preview = new PreviewResult(StrokeCollectionExtension.PreviewEmpty( ).Bitmap, fit);
    }

    private static FrameworkElement FindFrame(MainWindow window, Page page)
    {
        return FindByName(window, page, FrameName);
    }

    private static FrameworkElement FindBox(MainWindow window, Page page)
    {
        return FindByName(window, page, BoxName);
    }

    private static FrameworkElement FindByName(MainWindow window, Page page, string name)
    {
        var container = window.PagePreviewsBox.ItemContainerGenerator.ContainerFromItem(page) as ListViewItem;
        Assert.NotNull(container);

        var found = Descendants(container).OfType<FrameworkElement>( ).FirstOrDefault(e => e.Name == name);
        Assert.NotNull(found);

        return found;
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;

            foreach (var descendant in Descendants(child))
            {
                yield return descendant;
            }
        }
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

    private static void Outline(MainWindow window)
    {
        window.AllPageToggle.IsChecked = true;
        window.AllPageToggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
    }
}
