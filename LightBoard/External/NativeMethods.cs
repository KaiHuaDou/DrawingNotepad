using System;
using System.Collections.Generic;
using System.Windows;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.WindowsAndMessaging;

namespace LightBoard.External;

// 窗口位置、样式与形状
internal static partial class NativeMethods
{
    /// <summary>
    /// 取窗口的物理像素矩形
    /// </summary>
    public static bool TryGetWindowBounds(IntPtr hWnd, out (int Left, int Top, int Width, int Height) bounds)
    {
        bounds = default;

        if (hWnd == IntPtr.Zero || !PInvoke.GetWindowRect((HWND) hWnd, out var rect))
        {
            return false;
        }

        bounds = (rect.left, rect.top, rect.right - rect.left, rect.bottom - rect.top);
        return true;
    }

    /// <summary>
    /// 把窗口按物理像素钉在指定矩形上并置顶，不激活它；above 非空时插在 above 窗口之下
    /// </summary>
    public static void PinTopmost(IntPtr hWnd, (int Left, int Top, int Width, int Height) bounds, IntPtr above = default)
    {
        if (hWnd == IntPtr.Zero)
        {
            return;
        }

        PInvoke.SetWindowPos(
            (HWND) hWnd,
            above == IntPtr.Zero ? new HWND(-1) : (HWND) above,
            bounds.Left,
            bounds.Top,
            bounds.Width,
            bounds.Height,
            SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE | SET_WINDOW_POS_FLAGS.SWP_SHOWWINDOW);
    }

    /// <summary>
    /// 只移动置顶窗口到物理像素位置，不改变尺寸与层级
    /// </summary>
    public static void MoveWindowTo(IntPtr hWnd, int left, int top)
    {
        if (hWnd == IntPtr.Zero)
        {
            return;
        }

        PInvoke.SetWindowPos(
            (HWND) hWnd,
            new HWND(0),
            left,
            top,
            0,
            0,
            SET_WINDOW_POS_FLAGS.SWP_NOSIZE | SET_WINDOW_POS_FLAGS.SWP_NOZORDER | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE);
    }

    /// <summary>
    /// 把置顶窗口提到置顶组最上层，不移动、不改变尺寸、不激活
    /// </summary>
    public static void RaiseTopmost(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero)
        {
            return;
        }

        PInvoke.SetWindowPos(
            (HWND) hWnd,
            new HWND(-1),
            0,
            0,
            0,
            0,
            SET_WINDOW_POS_FLAGS.SWP_NOMOVE | SET_WINDOW_POS_FLAGS.SWP_NOSIZE | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE);
    }

    /// <summary>
    /// 取鼠标光标的物理像素坐标
    /// </summary>
    public static bool TryGetCursorPosition(out int x, out int y)
    {
        x = 0;
        y = 0;

        if (!PInvoke.GetCursorPos(out var point))
        {
            return false;
        }

        x = point.X;
        y = point.Y;
        return true;
    }

    /// <summary>
    /// 分层窗口样式；DWM 合成下 WPF 画面按像素的 alpha 透出下层
    /// </summary>
    public static void SetLayered(IntPtr hWnd, bool layered)
    {
        if (hWnd == IntPtr.Zero)
        {
            return;
        }

        var style = (long) PInvoke.GetWindowLong((HWND) hWnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);
        var target = layered ? style | 0x00080000L : style & ~0x00080000L;
        if (target != style)
        {
            _ = PInvoke.SetWindowLong((HWND) hWnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE, (int) target);
        }
    }

    /// <summary>
    /// 窗口形状：只保留给定矩形，其余不属窗口，鼠标与笔直接落到后方
    /// </summary>
    public static void SetWindowRegion(IntPtr hWnd, List<Rect> rects, DpiScale dpi)
    {
        if (hWnd == IntPtr.Zero)
        {
            return;
        }

        var region = PInvoke.CreateRectRgn(0, 0, 0, 0);

        foreach (var rect in rects)
        {
            var part = PInvoke.CreateRectRgn(
                (int) Math.Round(rect.Left * dpi.DpiScaleX),
                (int) Math.Round(rect.Top * dpi.DpiScaleY),
                (int) Math.Round(rect.Right * dpi.DpiScaleX),
                (int) Math.Round(rect.Bottom * dpi.DpiScaleY));

            _ = PInvoke.CombineRgn(region, region, part, RGN_COMBINE_MODE.RGN_OR);
            PInvoke.DeleteObject(part);
        }

        // 成功时区域由系统接管，失败时要自己删
        if (PInvoke.SetWindowRgn((HWND) hWnd, region, true) == 0)
        {
            PInvoke.DeleteObject(region);
        }
    }

    public static void ClearWindowRegion(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero)
        {
            return;
        }

        _ = PInvoke.SetWindowRgn((HWND) hWnd, default, true);
    }
}
