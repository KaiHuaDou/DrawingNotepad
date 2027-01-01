using System;
using System.Diagnostics;

using Windows.Win32;

namespace LightBoard.External;

// PowerPoint 放映窗口查找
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
                Log.Warning($"放映批注：读取放映窗口进程失败：{e.Message}（0x{e.HResult:X8}）");
                return true;
            }

            found = hWnd;
            return false;
        }, 0);

        return found;
    }
}
