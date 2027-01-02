using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;

using Windows.Win32;
using Windows.Win32.Devices.HumanInterfaceDevice;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input;
using Windows.Win32.UI.WindowsAndMessaging;

namespace InkCanvasNext.RawInput;

/// <summary>
/// Raw Input 采集、设备查询与触摸解析用到的 Win32 调用
/// </summary>
internal static unsafe class NativeMethods
{
    internal const uint WmQuit = 0x0012;
    internal const int HidpStatusSuccess = 0x00110000;

    private const ushort DigitizerPage = 0x0D;
    private const ushort TouchScreenUsage = 0x04;
    private const ushort GenericDesktopPage = 0x01;
    private const ushort MouseUsage = 0x02;

    // user32 随进程常驻，解析一次导出地址即可，模块句柄不释放
    private static readonly nint getPointerDeviceRectsProc = FindPointerDeviceRectsProc( );

    internal static Rect VirtualScreenPixels => new(
        PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_XVIRTUALSCREEN),
        PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_YVIRTUALSCREEN),
        PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CXVIRTUALSCREEN),
        PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CYVIRTUALSCREEN));

    internal static Rect PrimaryScreenPixels => new(
        0,
        0,
        PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CXSCREEN),
        PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CYSCREEN));

    internal static bool HasRawInputDevices( )
    {
        var devices = EnumerateRawDevices( );
        foreach (var device in devices)
        {
            if (TryGetDeviceInfo(device.hDevice, out var info)
                && info.dwType == RID_DEVICE_INFO_TYPE.RIM_TYPEMOUSE)
            {
                return true;
            }
        }

        return GetTouchScreens( ).Length > 0;
    }

    internal static HANDLE[] GetTouchScreens( )
    {
        var devices = EnumerateRawDevices( );
        var result = new List<HANDLE>( );
        foreach (var device in devices)
        {
            if (TryGetDeviceInfo(device.hDevice, out var info)
                && info.dwType == RID_DEVICE_INFO_TYPE.RIM_TYPEHID
                && info.hid.usUsagePage == DigitizerPage
                && info.hid.usUsage == TouchScreenUsage)
            {
                result.Add(device.hDevice);
            }
        }

        return [.. result];
    }

    internal static bool RegisterRawDevices(HWND target)
    {
        var devices = stackalloc RAWINPUTDEVICE[2]
        {
            new RAWINPUTDEVICE
            {
                usUsagePage = DigitizerPage,
                usUsage = TouchScreenUsage,
                dwFlags = RAWINPUTDEVICE_FLAGS.RIDEV_INPUTSINK | RAWINPUTDEVICE_FLAGS.RIDEV_DEVNOTIFY,
                hwndTarget = target
            },
            new RAWINPUTDEVICE
            {
                usUsagePage = GenericDesktopPage,
                usUsage = MouseUsage,
                dwFlags = RAWINPUTDEVICE_FLAGS.RIDEV_INPUTSINK,
                hwndTarget = target
            }
        };

        return PInvoke.RegisterRawInputDevices(devices, 2, (uint) sizeof(RAWINPUTDEVICE));
    }

    internal static void UnregisterRawDevices( )
    {
        var devices = stackalloc RAWINPUTDEVICE[2]
        {
            new RAWINPUTDEVICE
            {
                usUsagePage = DigitizerPage,
                usUsage = TouchScreenUsage,
                dwFlags = RAWINPUTDEVICE_FLAGS.RIDEV_REMOVE
            },
            new RAWINPUTDEVICE
            {
                usUsagePage = GenericDesktopPage,
                usUsage = MouseUsage,
                dwFlags = RAWINPUTDEVICE_FLAGS.RIDEV_REMOVE
            }
        };

        PInvoke.RegisterRawInputDevices(devices, 2, (uint) sizeof(RAWINPUTDEVICE));
    }

    internal static bool TryReadRawInput(LPARAM handle, byte* buffer, uint bufferSize)
    {
        var size = bufferSize;
        return PInvoke.GetRawInputData(
            new HRAWINPUT(handle),
            RAW_INPUT_DATA_COMMAND_FLAGS.RID_INPUT,
            buffer,
            &size,
            (uint) sizeof(RAWINPUTHEADER)) != uint.MaxValue;
    }

    internal static uint ReadRawInputBuffer(Span<RAWINPUT> entries, ref uint size)
    {
        return PInvoke.GetRawInputBuffer(entries, ref size, (uint) sizeof(RAWINPUTHEADER));
    }

    internal static bool TryGetDeviceInfo(HANDLE device, out RID_DEVICE_INFO info)
    {
        var size = (uint) Marshal.SizeOf<RID_DEVICE_INFO>( );
        var value = new RID_DEVICE_INFO { cbSize = size };
        var result = PInvoke.GetRawInputDeviceInfo(
            device,
            RAW_INPUT_DEVICE_INFO_COMMAND.RIDI_DEVICEINFO,
            &value,
            &size) != uint.MaxValue;
        info = value;
        return result;
    }

    internal static bool TryGetPreparsedDataSize(HANDLE device, out uint size)
    {
        uint required = 1;
        if (PInvoke.GetRawInputDeviceInfo(
                device,
                RAW_INPUT_DEVICE_INFO_COMMAND.RIDI_PREPARSEDDATA,
                null,
                &required) == uint.MaxValue)
        {
            size = 0;
            return false;
        }

        size = required;
        return true;
    }

    internal static bool TryGetPreparsedData(HANDLE device, void* buffer, uint size)
    {
        return PInvoke.GetRawInputDeviceInfo(
            device,
            RAW_INPUT_DEVICE_INFO_COMMAND.RIDI_PREPARSEDDATA,
            buffer,
            &size) != uint.MaxValue;
    }

    internal static bool TryGetHidCaps(PHIDP_PREPARSED_DATA preparsed, out HIDP_CAPS caps)
    {
        return PInvoke.HidP_GetCaps(preparsed, out caps) == HidpStatusSuccess;
    }

    internal static bool TryGetLinkCollectionNodes(
        PHIDP_PREPARSED_DATA preparsed,
        HIDP_LINK_COLLECTION_NODE* nodes,
        uint* count)
    {
        return PInvoke.HidP_GetLinkCollectionNodes(nodes, count, preparsed) == HidpStatusSuccess;
    }

    internal static bool TryGetValueCaps(
        PHIDP_PREPARSED_DATA preparsed,
        HIDP_VALUE_CAPS* caps,
        ushort* count)
    {
        return PInvoke.HidP_GetValueCaps(HIDP_REPORT_TYPE.HidP_Input, caps, count, preparsed) == HidpStatusSuccess;
    }

    internal static bool TryGetUsageValue(
        PHIDP_PREPARSED_DATA preparsed,
        PSTR report,
        uint length,
        ushort page,
        ushort link,
        ushort usage,
        out uint value)
    {
        return PInvoke.HidP_GetUsageValue(
            HIDP_REPORT_TYPE.HidP_Input,
            page,
            link,
            usage,
            out value,
            preparsed,
            report,
            length) == HidpStatusSuccess;
    }

    internal static int GetUsages(
        PHIDP_PREPARSED_DATA preparsed,
        PSTR report,
        uint length,
        ushort page,
        ushort link,
        Span<ushort> usages,
        out uint count)
    {
        var active = (uint) usages.Length;
        var status = unchecked((int) PInvoke.HidP_GetUsages(
            HIDP_REPORT_TYPE.HidP_Input,
            page,
            link,
            usages,
            ref active,
            preparsed,
            report,
            length));
        count = status == HidpStatusSuccess ? active : 0;
        return status;
    }

    internal static Rect GetDeviceDisplayRect(HANDLE device)
    {
        if (getPointerDeviceRectsProc != 0)
        {
            var fn = (delegate* unmanaged[Stdcall]<nint, RECT*, RECT*, int>) getPointerDeviceRectsProc;
            RECT pointerRect = default;
            RECT displayRect = default;
            if (fn((nint) device.Value, &pointerRect, &displayRect) != 0
                && displayRect.right > displayRect.left
                && displayRect.bottom > displayRect.top)
            {
                return new Rect(
                    displayRect.left,
                    displayRect.top,
                    displayRect.right - displayRect.left,
                    displayRect.bottom - displayRect.top);
            }
        }

        return PrimaryScreenPixels;
    }

    private static nint FindPointerDeviceRectsProc( )
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(8)
            || !NativeLibrary.TryLoad("user32.dll", out var module)
            || !NativeLibrary.TryGetExport(module, "GetPointerDeviceRects", out var address))
        {
            return 0;
        }

        return address;
    }

    internal static bool IsWindowAtPoint(IntPtr window, Point screen)
    {
        var point = new System.Drawing.Point
        {
            X = (int) Math.Round(screen.X),
            Y = (int) Math.Round(screen.Y)
        };
        return PInvoke.WindowFromPoint(point) == (HWND) window;
    }

    internal static ushort RegisterWindowClass(string className, WNDPROC procedure)
    {
        fixed (char* pName = className)
        {
            var cls = new WNDCLASSEXW
            {
                cbSize = (uint) Marshal.SizeOf<WNDCLASSEXW>( ),
                lpfnWndProc = procedure,
                lpszClassName = new PCWSTR(pName)
            };
            return PInvoke.RegisterClassEx(cls);
        }
    }

    internal static HWND CreateMessageOnlyWindow(string className)
    {
        fixed (char* pName = className)
        {
            return PInvoke.CreateWindowEx(
                0,
                new PCWSTR(pName),
                null,
                default,
                0,
                0,
                0,
                0,
                new HWND(-3),
                default,
                default,
                null);
        }
    }

    internal static void DestroyWindow(HWND window)
    {
        PInvoke.DestroyWindow(window);
    }

    internal static void PostQuit(HWND window)
    {
        PInvoke.PostMessage(window, WmQuit, default, default);
    }

    internal static bool TryGetMessage(HWND window, out MSG message)
    {
        return PInvoke.GetMessage(out message, window, 0, 0) > 0;
    }

    internal static LRESULT DispatchMessage(MSG message)
    {
        return PInvoke.DispatchMessage(message);
    }

    internal static LRESULT DefWindowProc(HWND hwnd, uint message, WPARAM wParam, LPARAM lParam)
    {
        return PInvoke.DefWindowProc(hwnd, message, wParam, lParam);
    }

    private static RAWINPUTDEVICELIST[] EnumerateRawDevices( )
    {
        uint count = 1;
        var entrySize = (uint) sizeof(RAWINPUTDEVICELIST);
        if (PInvoke.GetRawInputDeviceList(null, &count, entrySize) == uint.MaxValue)
        {
            return [];
        }

        var devices = new RAWINPUTDEVICELIST[count];
        fixed (RAWINPUTDEVICELIST* pDevices = devices)
        {
            if (PInvoke.GetRawInputDeviceList(pDevices, &count, entrySize) == uint.MaxValue)
            {
                return [];
            }
        }

        return devices;
    }
}
