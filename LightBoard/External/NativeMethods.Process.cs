using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace LightBoard.External;

// 切换到其他进程的主窗口
internal static partial class NativeMethods
{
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
