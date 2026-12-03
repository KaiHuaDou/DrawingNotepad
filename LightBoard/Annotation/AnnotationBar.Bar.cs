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

    private const double BaseBarHeight = 55;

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

    // 工具栏倍率只改本地尺寸，屏幕尺寸要乘倍率
    private void ApplyToolbarScale( )
    {
        toolbarScale = SettingsStore.Current.EffectiveToolbarScale;
        if (toolbarScale == 1)
        {
            return;
        }

        var transform = new ScaleTransform(toolbarScale, toolbarScale);
        transform.Freeze( );

        Bar.LayoutTransform = transform;
        Pager.LayoutTransform = transform;
        SelectionBorder.LayoutTransform = transform;

        // 缓存的是旧倍率下量得的尺寸
        selectionBorderSize = null;
    }

    // 未拖动过时跟着窗口尺寸走，落在底部居中
    private void PlaceBar( )
    {
        if (barMoved || Bar.ActualWidth <= 0 || ActualWidth <= 0)
        {
            return;
        }

        BarTransform.X = (ActualWidth - BarWidth) / 2;
        BarTransform.Y = ActualHeight - BarHeight - BarGap;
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

        var hwnd = new WindowInteropHelper(this).Handle;
        var rects = new List<Rect>(2);
        AddRegion(Bar, rects);
        AddRegion(Pager, rects);

        if (rects.Count > 0)
        {
            NativeMethods.SetWindowRegion(hwnd, rects, VisualTreeHelper.GetDpi(this));
        }
    }

    private void AddRegion(FrameworkElement element, List<Rect> rects)
    {
        if (!element.IsVisible || element.ActualWidth <= 0 || element.ActualHeight <= 0)
        {
            return;
        }

        rects.Add(element.TransformToAncestor(this).TransformBounds(new Rect(element.RenderSize)));
    }

    private void MoreToggleClick(object o, RoutedEventArgs e)
    {
        ApplyExpand(MoreToggle.IsChecked == true);
    }

    private void ApplyExpand(bool expanded)
    {
        MoreToggle.IsChecked = expanded;
        MoreToggle.Tag = expanded ? "\uE70D" : "\uE70E";
        rowExpanded = expanded;

        if (collapsed)
        {
            return;
        }

        ResizeBar(expanded ? BaseBarHeight * 2 : BaseBarHeight);
    }

    // 单击手柄把整栏收成一个按钮，再单击还原
    private void ToggleCollapse( )
    {
        collapsed = !collapsed;
        BarRow.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
        BarBody.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;

        ResizeBar(collapsed ? double.NaN : rowExpanded ? BaseBarHeight * 2 : BaseBarHeight);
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
