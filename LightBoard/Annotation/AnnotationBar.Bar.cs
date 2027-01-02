using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

using LightBoard.External;

namespace LightBoard;

// 批注栏本体：位置、拖动、折叠、展开、窗口形状与工具栏倍率
public partial class AnnotationBar
{
    private const double BarGap = 20;

    private const double BaseBarHeight = 54;

    private const double DragThreshold = 4;

    private double toolbarScale = LightBoardSettings.ToolbarScaleDefault;
    private bool barMoved;
    private bool collapsed;
    private bool rowExpanded;
    private bool pressing;
    private bool dragged;
    private Point dragStart;
    private Point barStart;

    private double BarWidth => Bar.ActualWidth * toolbarScale;

    private double BarHeight => Bar.ActualHeight * toolbarScale;

    // 放映批注栏默认贴住放映窗口底边，屏幕批注仍留出间隙
    private double BottomGap => Mode == AnnotationBarMode.SlideShow ? 0 : BarGap;

    private Visibility PagerVisibility => Mode == AnnotationBarMode.SlideShow && !collapsed ? Visibility.Visible : Visibility.Collapsed;

    // 工具栏倍率只改本地尺寸，屏幕尺寸要乘倍率
    private void ApplyToolbarScale( )
    {
        toolbarScale = SettingsStore.Current.EffectiveToolbarScale;
        SelectionToolbar.Scale = toolbarScale;
        if (toolbarScale == 1)
        {
            return;
        }

        var transform = new ScaleTransform(toolbarScale, toolbarScale);
        transform.Freeze( );

        Bar.LayoutTransform = transform;
        LeftPager.LayoutTransform = transform;
        RightPager.LayoutTransform = transform;
    }

    // 未拖动过时跟着窗口尺寸走，落在底部居中
    private void PlaceBar( )
    {
        if (barMoved || Bar.ActualWidth <= 0 || ActualWidth <= 0)
        {
            return;
        }

        BarTransform.X = (ActualWidth - BarWidth) / 2;
        BarTransform.Y = ActualHeight - BarHeight - BottomGap;

        // 区域只由布局回调刷新，改完位置要自己补一次，否则栏被裁在旧位置
        UpdateWindowRegion( );
    }

    private void ClampBar( )
    {
        BarTransform.X = Math.Clamp(BarTransform.X, 0, Math.Max(0, ActualWidth - BarWidth));
        BarTransform.Y = Math.Clamp(BarTransform.Y, 0, Math.Max(0, ActualHeight - BarHeight));
    }

    // 穿透时窗口只剩批注栏与翻页栏，其余位置不属窗口，鼠标与笔直接落到后方。
    // 退出穿透由 ApplyCursorMode 清区域，这里不重复写
    private void UpdateWindowRegion( )
    {
        if (!cursorMode)
        {
            return;
        }

        var rects = new List<Rect>(3);
        AddRegion(Bar, rects);
        AddRegion(LeftPager, rects);
        AddRegion(RightPager, rects);

        // 空区域等于整窗不属窗口，什么都看不见也点不到；还没算出行时先保留上次的区域
        if (rects.Count == 0)
        {
            return;
        }

        NativeMethods.SetWindowRegion(new WindowInteropHelper(this).Handle, rects, VisualTreeHelper.GetDpi(this));
        FollowInkOverlay( );
    }

    // 用 Visibility 而不是 IsVisible：窗口刚出现时 IsVisible 仍为 false，区域会被算成空
    private void AddRegion(FrameworkElement element, List<Rect> rects)
    {
        if (element.Visibility != Visibility.Visible || element.ActualWidth <= 0 || element.ActualHeight <= 0)
        {
            return;
        }

        rects.Add(element.TransformToAncestor(this).TransformBounds(new Rect(element.RenderSize)));
    }

    private bool CompactBar => Mode == AnnotationBarMode.Screen && cursorMode;

    private void MoreToggleClick(object o, RoutedEventArgs e)
    {
        ApplyExpand(MoreToggle.IsChecked == true);
    }

    private void ApplyExpand(bool expanded)
    {
        MoreToggle.IsChecked = expanded;
        MoreToggle.Tag = expanded ? "\uF2A4" : "\uF2B7";
        rowExpanded = expanded;
        ApplyBarState( );
    }

    // 单击手柄把整栏收成一个按钮，再单击还原
    private void ToggleCollapse( )
    {
        collapsed = !collapsed;
        ApplyBarState( );
    }

    // 屏幕批注穿透时只留手柄、穿透、清屏与退出
    private void ApplyBarState( )
    {
        var compact = CompactBar;

        BarRow.Visibility = collapsed || compact ? Visibility.Collapsed : Visibility.Visible;
        BarBody.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
        LeftPager.Visibility = PagerVisibility;
        RightPager.Visibility = PagerVisibility;

        var hidden = compact ? Visibility.Collapsed : Visibility.Visible;
        ColorSwatches.Visibility = hidden;
        PenToolsPanel.Visibility = hidden;
        EraseToolsPanel.Visibility = hidden;
        HistoryPanel.Visibility = hidden;
        MoreToolsPanel.Visibility = hidden;

        if (IsLoaded)
        {
            ResizeBar(collapsed ? double.NaN : rowExpanded && !compact ? BaseBarHeight * 2 : BaseBarHeight);
        }
    }

    // 高度变化时保持下沿不动
    private void ResizeBar(double height)
    {
        var bottom = BarTransform.Y + BarHeight;
        Bar.Height = height;
        Bar.UpdateLayout( );
        BarTransform.Y = bottom - BarHeight;
        ClampBar( );
        UpdateWindowRegion( );
    }

    // 手柄只走隧道路由：按下吃掉，抬起按是否拖动决定折叠，避免按钮自身的 Click 重复触发
    private void HandlePreviewMouseLeftButtonDown(object o, MouseButtonEventArgs e)
    {
        if (o is not Button button)
        {
            return;
        }

        dragStart = e.GetPosition(this);
        barStart = new Point(BarTransform.X, BarTransform.Y);
        pressing = true;
        dragged = false;
        button.CaptureMouse( );
        e.Handled = true;
    }

    private void HandlePreviewMouseMove(object o, MouseEventArgs e)
    {
        if (!pressing)
        {
            return;
        }

        var point = e.GetPosition(this);
        if (!dragged)
        {
            if (Math.Abs(point.X - dragStart.X) < DragThreshold && Math.Abs(point.Y - dragStart.Y) < DragThreshold)
            {
                return;
            }

            dragged = true;
            barMoved = true;
        }

        BarTransform.X = barStart.X + (point.X - dragStart.X);
        BarTransform.Y = barStart.Y + (point.Y - dragStart.Y);
        ClampBar( );

        // 区域会裁掉栏的新位置，拖动过程里要跟着换
        UpdateWindowRegion( );
    }

    private void HandlePreviewMouseLeftButtonUp(object o, MouseButtonEventArgs e)
    {
        if (!pressing)
        {
            return;
        }

        var moved = dragged;
        pressing = false;
        dragged = false;

        if (o is Button button)
        {
            button.ReleaseMouseCapture( );
        }

        e.Handled = true;

        if (moved)
        {
            UpdateWindowRegion( );
            return;
        }

        ToggleCollapse( );
    }

    private void HandleLostMouseCapture(object o, MouseEventArgs e)
    {
        pressing = false;
    }
}
