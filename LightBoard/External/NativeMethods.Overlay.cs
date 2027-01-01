using System;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace LightBoard.External;

// 穿透墨迹覆盖窗口的原生部分：只显示，不参与任何命中测试
internal static partial class NativeMethods
{
    private const long ExtendedTransparent = 0x00000020L;
    private const long ExtendedToolWindow = 0x00000080L;
    private const long ExtendedNoActivate = 0x08000000L;

    /// <summary>
    /// 让窗口跳过鼠标命中测试，只负责显示
    /// </summary>
    public static void DisableInput(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero)
        {
            return;
        }

        var style = (long) PInvoke.GetWindowLong((HWND) hWnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);
        var target = style | ExtendedTransparent | ExtendedToolWindow | ExtendedNoActivate;

        _ = PInvoke.SetWindowLong((HWND) hWnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE, (int) target);
    }

    /// <summary>
    /// 点击与拖动不激活窗口，并把窗口排除在任务栏与 Alt+Tab 之外
    /// </summary>
    public static void DisableActivation(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero)
        {
            return;
        }

        var style = (long) PInvoke.GetWindowLong((HWND) hWnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);
        var target = style | ExtendedToolWindow | ExtendedNoActivate;

        _ = PInvoke.SetWindowLong((HWND) hWnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE, (int) target);
    }

    /// <summary>
    /// 按物理像素把窗口放到锚点窗口正下方并置顶，不激活
    /// </summary>
    public static void PlaceBelow(IntPtr hWnd, IntPtr anchor, (int Left, int Top, int Width, int Height) bounds)
    {
        if (hWnd == IntPtr.Zero || anchor == IntPtr.Zero)
        {
            return;
        }

        PInvoke.SetWindowPos(
            (HWND) hWnd,
            (HWND) anchor,
            bounds.Left,
            bounds.Top,
            bounds.Width,
            bounds.Height,
            SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE | SET_WINDOW_POS_FLAGS.SWP_SHOWWINDOW);
    }
}
