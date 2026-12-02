using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.WindowsAndMessaging;

namespace LightBoard.External;

internal static class NativeMethods
{
    private const uint VirtualKeyF9 = 0x70;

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

    /// <summary>
    /// 穿透期的全局恢复键：穿透后前台可能落在别的应用，窗口键盘收不到，只有系统级热键还能用
    /// </summary>
    public static void SetPassThroughHotkey(IntPtr hWnd, int id, bool enabled)
    {
        if (hWnd == IntPtr.Zero)
        {
            return;
        }

        if (enabled)
        {
            _ = PInvoke.RegisterHotKey((HWND) hWnd, id, HOT_KEY_MODIFIERS.MOD_NOREPEAT, VirtualKeyF9);
        }
        else
        {
            _ = PInvoke.UnregisterHotKey((HWND) hWnd, id);
        }
    }

    public static void SwitchTo(string processName)
    {
        using var process = VisibleProcess(processName);

        var hWnd = process?.MainWindowHandle ?? IntPtr.Zero;

        if (hWnd == IntPtr.Zero)
        {
            return;
        }

        var window = (HWND) hWnd;

        RestoreWindow(window);
        PInvoke.SetForegroundWindow(window);
    }

    /// <summary>
    /// 同名进程中第一个有可见主窗口的进程；没有时返回 null。调用方负责释放
    /// </summary>
    public static Process? VisibleProcess(string processName)
    {
        foreach (var process in Process.GetProcessesByName(processName))
        {
            if (process.MainWindowHandle == IntPtr.Zero)
            {
                process.Dispose( );
                continue;
            }

            return process;
        }

        return null;
    }

    /// <summary>
    /// 仅不可见的窗口需要还原：最小化且最小化前是最大化时按最大化还原
    /// </summary>
    private static void RestoreWindow(HWND window)
    {
        var placement = new WINDOWPLACEMENT { length = (uint) Marshal.SizeOf<WINDOWPLACEMENT>( ) };

        if (!PInvoke.GetWindowPlacement(window, ref placement))
        {
            return;
        }

        if (placement.showCmd == SHOW_WINDOW_CMD.SW_SHOWMINIMIZED)
        {
            var maximized = (placement.flags & WINDOWPLACEMENT_FLAGS.WPF_RESTORETOMAXIMIZED) != 0;
            PInvoke.ShowWindow(window, maximized ? SHOW_WINDOW_CMD.SW_SHOWMAXIMIZED : SHOW_WINDOW_CMD.SW_RESTORE);
        }
        else if (placement.showCmd == SHOW_WINDOW_CMD.SW_HIDE)
        {
            PInvoke.ShowWindow(window, SHOW_WINDOW_CMD.SW_SHOWNA);
        }
    }
}
