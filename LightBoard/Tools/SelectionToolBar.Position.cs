using System;
using System.Windows;

namespace LightBoard;

// 选区工具条定位：吸附到选区包围盒，随视图变化更新，超出可视区或选区不可见时隐藏
public partial class SelectionToolBar
{
    private void UpdateVisibility( )
    {
        if (!Active || Tools?.Canvas.HasSelection != true)
        {
            Visibility = Visibility.Collapsed;
            return;
        }

        Visibility = Visibility.Visible;
        UpdatePosition( );
    }

    private void UpdatePosition( )
    {
        if (positioning || !Active || Tools is null)
        {
            return;
        }

        positioning = true;
        try
        {
            if (Parent is not UIElement parent)
            {
                return;
            }

            var canvas = Tools.Canvas;
            var bounds = canvas.GetSelectionScreenBounds(parent);
            var viewport = canvas.GetCanvasViewportBounds(parent);
            if (bounds is not Rect b || viewport is not Rect vp)
            {
                Visibility = Visibility.Collapsed;
                return;
            }

            // 只保留选区在可视区内的部分；完全不可见则隐藏工具栏
            var visible = b;
            visible.Intersect(vp);
            if (visible.IsEmpty)
            {
                Visibility = Visibility.Collapsed;
                return;
            }

            Visibility = Visibility.Visible;

            var size = toolbarSize ??= MeasureSelectionBorder( );
            var w = size.Width;
            var h = size.Height;

            // 吸附到选区可见部分左下角；下方放不下则移到选区上方
            var x = visible.Left;
            var y = visible.Bottom + InkCanvasNext.InkCanvasNext.SelectionToolbarGap;
            if (y + h > vp.Bottom)
            {
                y = visible.Top - h - InkCanvasNext.InkCanvasNext.SelectionToolbarGap;
            }

            // 双向夹紧到可视区，保证工具栏完全可见
            x = Math.Clamp(x, vp.Left, Math.Max(vp.Left, vp.Right - w));
            y = Math.Clamp(y, vp.Top, Math.Max(vp.Top, vp.Bottom - h));

            // 渲染变换只影响合成，不触发测量与排列；不足半个 DIP 的抖动不写
            if (Math.Abs(x - positionX) < 0.5 && Math.Abs(y - positionY) < 0.5)
            {
                return;
            }

            positionX = x;
            positionY = y;
            offset.X = x;
            offset.Y = y;
        }
        finally
        {
            positioning = false;
        }
    }

    private Size MeasureSelectionBorder( )
    {
        SelectionBorder.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = SelectionBorder.DesiredSize;
        // 子元素已应用布局倍率，换算到父面板坐标要乘工具栏倍率
        if (size.Width <= 0)
        {
            size.Width = SelectionBorder.ActualWidth;
        }

        if (size.Height <= 0)
        {
            size.Height = SelectionBorder.ActualHeight;
        }

        return new Size(size.Width * Scale, size.Height * Scale);
    }
}
