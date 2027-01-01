using System;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

using LightBoard.External;

namespace LightBoard;

// 任意按钮按下可拖动面板，单击由按钮自身处理；松手后停靠
public sealed partial class SidePanel
{
    private const double DragThreshold = 4;

    private bool pressing;
    private bool dragged;
    private int dragStartX;
    private int dragStartY;
    private int windowStartX;
    private int windowStartY;
    private ButtonBase? pressedButton;

    private void RootPreviewMouseLeftButtonDown(object o, MouseButtonEventArgs e)
    {
        var button = FindButton(e.OriginalSource as DependencyObject);
        if (button is null)
        {
            return;
        }

        var handle = new WindowInteropHelper(this).Handle;
        if (!NativeMethods.TryGetCursorPosition(out var x, out var y) || !NativeMethods.TryGetWindowBounds(handle, out var bounds))
        {
            return;
        }

        dragStartX = x;
        dragStartY = y;
        windowStartX = bounds.Left;
        windowStartY = bounds.Top;
        pressing = true;
        dragged = false;
        pressedButton = button;
    }

    private void RootPreviewMouseMove(object o, MouseEventArgs e)
    {
        if (!pressing || !NativeMethods.TryGetCursorPosition(out var x, out var y))
        {
            return;
        }

        if (!dragged)
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            if (Math.Abs(x - dragStartX) < DragThreshold * dpi.DpiScaleX
                && Math.Abs(y - dragStartY) < DragThreshold * dpi.DpiScaleY)
            {
                return;
            }

            dragged = true;
        }

        NativeMethods.MoveWindowTo(new WindowInteropHelper(this).Handle, windowStartX + (x - dragStartX), windowStartY + (y - dragStartY));
    }

    private void RootPreviewMouseLeftButtonUp(object o, MouseButtonEventArgs e)
    {
        if (!pressing)
        {
            return;
        }

        var moved = dragged;
        var button = pressedButton;
        pressing = false;
        dragged = false;
        pressedButton = null;

        if (!moved)
        {
            return;
        }

        e.Handled = true;
        button?.ReleaseMouseCapture( );
        DockFromCurrentPosition( );
    }

    private void RootLostMouseCapture(object o, MouseEventArgs e)
    {
        if (!pressing)
        {
            return;
        }

        var moved = dragged;
        pressing = false;
        dragged = false;
        pressedButton = null;

        if (moved)
        {
            DockFromCurrentPosition( );
        }
    }

    private static ButtonBase? FindButton(DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is ButtonBase button)
            {
                return button;
            }

            source = source is Visual ? VisualTreeHelper.GetParent(source) : LogicalTreeHelper.GetParent(source);
        }

        return null;
    }

    private void DockFromCurrentPosition( )
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero || !NativeMethods.TryGetWindowBounds(handle, out var bounds))
        {
            ApplyPlacement( );
            return;
        }

        var centerX = bounds.Left + bounds.Width / 2;
        var centerY = bounds.Top + bounds.Height / 2;
        if (!NativeMethods.TryGetMonitorWorkAreaAt(centerX, centerY, out var work))
        {
            ApplyPlacement( );
            return;
        }

        state = new PanelState
        {
            Side = PanelGeometry.NearestSide(centerX, work.Left, work.Left + work.Width),
            Offset = PanelGeometry.OffsetFromCenter(centerY, work.Top, work.Height)
        };
        PanelStateStore.Save(statePath, state);
        ApplyPlacement(work);
    }
}
