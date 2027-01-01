using System;
using System.Runtime.InteropServices;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;

namespace LightBoard.External;

// 显示器与合成状态
internal static partial class NativeMethods
{
    /// <summary>
    /// DWM 合成是否开启；关闭时窗口无法透出下层内容
    /// </summary>
    public static bool IsCompositionEnabled( )
    {
        return PInvoke.DwmIsCompositionEnabled(out var enabled).Succeeded && enabled;
    }

    /// <summary>
    /// 取窗口所在显示器的物理像素矩形
    /// </summary>
    public static bool TryGetMonitorBounds(IntPtr hWnd, out (int Left, int Top, int Width, int Height) bounds)
    {
        bounds = default;

        if (hWnd == IntPtr.Zero)
        {
            return false;
        }

        var monitor = PInvoke.MonitorFromWindow((HWND) hWnd, MONITOR_FROM_FLAGS.MONITOR_DEFAULTTONEAREST);
        if (monitor.IsNull)
        {
            return false;
        }

        var info = new MONITORINFO { cbSize = (uint) Marshal.SizeOf<MONITORINFO>( ) };
        if (!PInvoke.GetMonitorInfo(monitor, ref info))
        {
            return false;
        }

        var rect = info.rcMonitor;
        bounds = (rect.left, rect.top, rect.right - rect.left, rect.bottom - rect.top);
        return true;
    }

    /// <summary>
    /// 取窗口所在显示器的工作区物理像素矩形，不含任务栏
    /// </summary>
    public static bool TryGetMonitorWorkArea(IntPtr hWnd, out (int Left, int Top, int Width, int Height) bounds)
    {
        bounds = default;

        if (hWnd == IntPtr.Zero)
        {
            return false;
        }

        var monitor = PInvoke.MonitorFromWindow((HWND) hWnd, MONITOR_FROM_FLAGS.MONITOR_DEFAULTTONEAREST);
        return TryGetWorkArea(monitor, out bounds);
    }

    /// <summary>
    /// 取指定物理像素坐标所在显示器的工作区矩形
    /// </summary>
    public static bool TryGetMonitorWorkAreaAt(int x, int y, out (int Left, int Top, int Width, int Height) bounds)
    {
        bounds = default;

        var monitor = PInvoke.MonitorFromPoint(new System.Drawing.Point { X = x, Y = y }, MONITOR_FROM_FLAGS.MONITOR_DEFAULTTONEAREST);
        return TryGetWorkArea(monitor, out bounds);
    }

    private static bool TryGetWorkArea(HMONITOR monitor, out (int Left, int Top, int Width, int Height) bounds)
    {
        bounds = default;

        if (monitor.IsNull)
        {
            return false;
        }

        var info = new MONITORINFO { cbSize = (uint) Marshal.SizeOf<MONITORINFO>( ) };
        if (!PInvoke.GetMonitorInfo(monitor, ref info))
        {
            return false;
        }

        var rect = info.rcWork;
        bounds = (rect.left, rect.top, rect.right - rect.left, rect.bottom - rect.top);
        return true;
    }
}
