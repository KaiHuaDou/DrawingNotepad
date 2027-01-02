using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

using InkCanvasNext;

namespace LightBoard;

public partial class MainWindow
{
    private ScrollViewer? pageScroll;

    private void AllPageToggleClick(object o, RoutedEventArgs e)
    {
        if (o is not ToggleButton { IsChecked: bool isChecked })
        {
            return;
        }

        ApplyPagePanel(isChecked);
    }

    // 页面列表面板的开合本体：事件处理器与折叠联动共用
    private void ApplyPagePanel(bool isChecked)
    {
        PagePreviewsBox.Visibility = isChecked ? Visibility.Visible : Visibility.Collapsed;
        SyncChrome( );

        var chrome = RightBorder.Padding.Left * 2 + RightBorder.BorderThickness.Left * 2;
        var fromWidth = RightBorder.ActualWidth;
        var fromHeight = RightBorder.ActualHeight;

        if (isChecked)
        {
            // 列宽在布局后才有值:恒值动画锁住当前尺寸补一次布局,测量瞬间面板不跳宽
            RightBorder.BeginAnimation(WidthProperty, HoldAnimation(fromWidth));
            RightBorder.BeginAnimation(HeightProperty, HoldAnimation(fromHeight));
            RightBorder.UpdateLayout( );
        }

        // 列宽与模板内衬的复合需求难以从外部拆解,容器生成后直接做无约束测量拿列表需求宽
        PagePreviewsBox.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var toWidth = Math.Max(PageButtonsRow.ActualWidth, isChecked ? PagePreviewsBox.DesiredSize.Width : 0) + chrome;
        if (isChecked)
        {
            // 展开瞬间视口近似零高，先滚到当前页，面板长出来时列表不跳
            ScrollCurrentPageIntoView( );
        }

        var toHeight = isChecked
            ? ActualHeight - RightBorder.Margin.Bottom
            : PageButtonsRow.ActualHeight + chrome;

        var widthAnimation = new DoubleAnimation
        {
            From = fromWidth,
            To = toWidth,
            Duration = TimeSpan.FromSeconds(0.1),
            EasingFunction = new CubicEase( ) { EasingMode = isChecked ? EasingMode.EaseIn : EasingMode.EaseOut }
        };
        widthAnimation.Completed += (_, _) =>
        {
            RightBorder.BeginAnimation(WidthProperty, null);
            RightBorder.Width = double.NaN;
        };

        var heightAnimation = new DoubleAnimation
        {
            From = fromHeight,
            To = toHeight,
            Duration = TimeSpan.FromSeconds(0.1),
            EasingFunction = new CubicEase( ) { EasingMode = isChecked ? EasingMode.EaseIn : EasingMode.EaseOut }
        };
        // 写回按当前 IsChecked 判定:连点时旧动画的 Completed 被替换吞掉,回调必须指向最终状态
        heightAnimation.Completed += (_, _) =>
        {
            RightBorder.BeginAnimation(HeightProperty, null);
            var expanded = AllPageToggle.IsChecked == true;
            RightBorder.Height = expanded ? ActualHeight - RightBorder.Margin.Bottom : double.NaN;

            if (expanded)
            {
                // 视口到最终尺寸后再滚一次，修正零高视口下的位置
                ScrollCurrentPageIntoView( );
            }
        };

        RightBorder.BeginAnimation(WidthProperty, widthAnimation);
        RightBorder.BeginAnimation(HeightProperty, heightAnimation);
    }

    // 列表收起时不参与布局，滚动请求会滞留在队列里，只在显示后调用
    private void ScrollCurrentPageIntoView( )
    {
        if (PagePreviewsBox is { Visibility: Visibility.Visible, SelectedItem: { } item })
        {
            PagePreviewsBox.ScrollIntoView(item);
        }
    }

    // 供测试宿主退订静态 PageChanged 事件，避免跨用例持有窗口引用
    internal void OnPageChanged(object? sender, EventArgs e)
    {
        // 翻页可能由快捷键或删除页触发，指针还按在旧页的框上
        EndViewportDrag( );

        var target = BoardState.PageIndex;

        UpdatePageUI( );
        PagePreviewsBox.SelectedIndex = target;
        ScrollCurrentPageIntoView( );

        SelectionToolbar.Visibility = Visibility.Collapsed;

        CanvasNext.ResetTouchState( );

        var page = BoardState.CurrentPage;

        // 先建立内容边界再恢复视图：背景页可能扩展画布，视图要按最终尺寸限制
        CanvasNext.Strokes = page.Strokes;
        CanvasNext.SetDocumentPage(DocumentRegistry.Image(page.Background), page.Background?.Box);
        CanvasNext.CurrentView = new View(page.Scale, page.OffsetX, page.OffsetY);

        // 构造期的首发早于事件订阅；新旧页视图相同时 CurrentView 也不发通知
        SyncCurrentPageViewport( );

        CanvasNext.SwapHistory(out _, page.History);

        // 视频层显隐随页面走
#if OPENCV
        SyncVideoOverlay( );
#endif
    }

    private void PagePreviewsBoxSelectionChanged(object o, SelectionChangedEventArgs e)
    {
        BoardState.SwitchPage(PagePreviewsBox.SelectedIndex);
    }

    // 列表是像素滚动,偏移与可滚高度都以 DIP 计;滚轮与触控板的小增量都按 delta 直接跟手,不做缓动
    private void PagePreviewsBoxMouseWheel(object o, MouseWheelEventArgs e)
    {
        // 拖动期间列表偏移必须固定：框的位移按列表坐标系累计
        if (viewportDragging)
        {
            e.Handled = true;
            return;
        }

        var scroll = pageScroll ??= FindScrollViewer(PagePreviewsBox);
        if (scroll is null)
        {
            return;
        }

        e.Handled = true;
        scroll.ScrollToVerticalOffset(Math.Clamp(scroll.VerticalOffset - e.Delta, 0, scroll.ScrollableHeight));
    }

    private static ScrollViewer? FindScrollViewer(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);

            if (child is ScrollViewer scroll)
            {
                return scroll;
            }

            if (FindScrollViewer(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    private void DeletePageClick(object o, RoutedEventArgs e)
    {
        if (o is not Button { DataContext: Page page })
        {
            return;
        }

        BoardState.DeletePage(BoardState.Pages.IndexOf(page));
        UpdatePageUI( );
        Dirty = true;

        // 视频页可能是被删的那一页
#if OPENCV
        SyncVideoOverlay( );
#endif
    }

    private void PrevPage(object o, RoutedEventArgs e)
    {
        BoardState.SwitchPage(BoardState.PageIndex - 1);
    }

    private void NewNextPage(object o, RoutedEventArgs e)
    {
        if (BoardState.PageIndex < BoardState.Pages.Count - 1)
        {
            BoardState.SwitchPage(BoardState.PageIndex + 1);
        }
        else
        {
            SaveCurrentViewToPage( );
            BoardState.NewPage( );
        }
    }

    internal void SaveCurrentViewToPage( )
    {
        var page = BoardState.CurrentPage;
        CanvasNext.SwapHistory(out var snapshot, null);
        page.History = snapshot;
        page.Scale = CanvasNext.CurrentScale;
        page.OffsetX = CanvasNext.OffsetX;
        page.OffsetY = CanvasNext.OffsetY;

        // 缩略图只在过期时重建（未改动的页翻过去再翻回来不再重算）
        page.RefreshPreview( );
    }

    private void UpdatePageUI( )
    {
        (AllPageToggle.Content as TextBlock)?.Text = $"{BoardState.PageIndex + 1}/{BoardState.Pages.Count}";
        NewNextPageButton.Tag = BoardState.PageIndex < BoardState.Pages.Count - 1 ? "\uF182" : "\uF10A";
        PrevPageButton.IsEnabled = BoardState.PageIndex > 0;
    }

    private static DoubleAnimation HoldAnimation(double value)
    {
        return new DoubleAnimation
        {
            From = value,
            To = value,
            Duration = TimeSpan.FromSeconds(0.1)
        };
    }
}
