using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.System.Com;
using Windows.Win32.UI.WindowsAndMessaging;

namespace LightBoard.External;

internal static partial class NativeMethods
{
    private const string SlideShowWindowClass = "screenClass";

    private const string PowerPointProcess = "POWERPNT";

    /// <summary>
    /// 找 PowerPoint 全屏放映窗口的句柄；没有放映时返回 0。
    /// 放映窗口的类名固定为 screenClass，COM 的 SlideShowWindow.HWND 在晚绑定时读不到
    /// </summary>
    public static IntPtr FindSlideShowWindow( )
    {
        var found = IntPtr.Zero;

        _ = PInvoke.EnumWindows((hWnd, _) =>
        {
            if (!PInvoke.IsWindowVisible(hWnd))
            {
                return true;
            }

            Span<char> name = stackalloc char[64];
            var length = PInvoke.GetClassName(hWnd, name);
            if (length <= 0 || !name[..length].SequenceEqual(SlideShowWindowClass))
            {
                return true;
            }

            PInvoke.GetWindowThreadProcessId(hWnd, out var processId);

            try
            {
                using var process = Process.GetProcessById((int) processId);
                if (!process.ProcessName.Equals(PowerPointProcess, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            catch (ArgumentException e)
            {
                App.LogMessage($"放映批注：读取放映窗口进程失败：{e.Message}（0x{e.HResult:X8}）");
                return true;
            }

            found = hWnd;
            return false;
        }, 0);

        return found;
    }

    /// <summary>
    /// DWM 合成是否开启；关闭时窗口无法透出下层内容
    /// </summary>
    public static bool IsCompositionEnabled( )
    {
        return PInvoke.DwmIsCompositionEnabled(out var enabled).Succeeded && enabled;
    }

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
    /// 把窗口按物理像素钉在指定矩形上并置顶，不激活它
    /// </summary>
    public static void PinTopmost(IntPtr hWnd, (int Left, int Top, int Width, int Height) bounds)
    {
        if (hWnd == IntPtr.Zero)
        {
            return;
        }

        PInvoke.SetWindowPos(
            (HWND) hWnd,
            new HWND(-1), // HWND_TOPMOST
            bounds.Left,
            bounds.Top,
            bounds.Width,
            bounds.Height,
            SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE | SET_WINDOW_POS_FLAGS.SWP_SHOWWINDOW);
    }

    /// <summary>
    /// 取运行对象表中以程序标识的类名字象注册的 COM 对象，没有时返回 null
    /// </summary>
    /// <param name="progId">程序标识，如 PowerPoint.Application</param>
    public static object? GetRunningObject(string progId)
    {
        if (PInvoke.CLSIDFromProgID(progId, out var clsid).Failed)
        {
            return null;
        }

        var target = "!" + clsid.ToString("B").ToUpperInvariant( );
        var found = GetRunningObjects(name => string.Equals(name, target, StringComparison.OrdinalIgnoreCase), out _);

        var value = found.Count > 0 ? found[0] : null;

        for (var i = 1; i < found.Count; i++)
        {
            _ = Marshal.ReleaseComObject(found[i]);
        }

        return value;
    }

    /// <summary>
    /// 枚举运行对象表，返回名字满足 <paramref name="match"/> 的 COM 对象；返回的对象由调用方接管
    /// </summary>
    /// <param name="match">条目名称匹配条件</param>
    /// <param name="enumerated">枚举到的条目总数，无法读取运行对象表时为 -1</param>
    public static unsafe List<object> GetRunningObjects(Func<string, bool> match, out int enumerated)
    {
        var found = new List<object>( );
        enumerated = -1;

        if (PInvoke.GetRunningObjectTable(0, out var table).Failed || table is null)
        {
            return found;
        }

        IBindCtx? context = null;
        IEnumMoniker? monikers = null;
        try
        {
            table.EnumRunning(out monikers);

            _ = PInvoke.CreateBindCtx(0, out context);

            var items = new IMoniker[1];
            var count = 0;

            // 一次只取一个，S_FALSE 即枚举到底
            while (monikers.Next(1, items, null) == 0)
            {
                count++;
                var moniker = items[0];
                try
                {
                    var name = GetMonikerName(moniker, context);
                    if (name is null || !match(name))
                    {
                        continue;
                    }

                    object? value = null;
                    try
                    {
                        table.GetObject(moniker, out value);
                    }
                    catch (Exception e) when (e is COMException or InvalidCastException)
                    {
                        App.LogMessage($"放映批注：读取运行对象 {name} 失败：{e.Message}（0x{e.HResult:X8}）");
                        continue;
                    }

                    if (value is not null)
                    {
                        found.Add(value);
                    }
                }
                finally
                {
                    _ = Marshal.ReleaseComObject(moniker);
                }
            }

            enumerated = count;
        }
        finally
        {
            if (monikers is not null)
            {
                _ = Marshal.ReleaseComObject(monikers);
            }

            if (context is not null)
            {
                _ = Marshal.ReleaseComObject(context);
            }

            _ = Marshal.ReleaseComObject(table);
        }

        return found;
    }

    private static unsafe string? GetMonikerName(IMoniker moniker, IBindCtx? context)
    {
        PWSTR raw;
        moniker.GetDisplayName(context, null, &raw);
        if (raw.Value is null)
        {
            return null;
        }

        var name = raw.ToString( );
        Marshal.FreeCoTaskMem((IntPtr) raw.Value);
        return name;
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
