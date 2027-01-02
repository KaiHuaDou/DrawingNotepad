#pragma warning disable CA2000

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Channels;

using Windows.Win32.Foundation;
using Windows.Win32.UI.Input;
using Windows.Win32.UI.WindowsAndMessaging;

using InkCanvasNext.RawInput;

namespace InkCanvasNext;

/// <summary>
/// 独立线程直读触摸屏 HID 与鼠标原始输入：绕开 Windows 指针栈合并与 WPF 派发节流
/// </summary>
internal sealed unsafe partial class RawInputCollector : IDisposable
{
    private const uint WmInput = 0x00FF;
    private const uint WmInputDeviceChange = 0x00FE;
    private const uint RawInputBufferCount = 64;

    private const string WindowClassName = "LightBoardRawInputMessageWindow";

    private static readonly Lock classGate = new( );
    private static readonly ConcurrentDictionary<HWND, RawInputCollector> windows = [];

    // 窗口类过程必须挂静态委托并按 HWND 路由：实例委托随收集器一起回收后，回调会破坏运行时
    private static readonly WNDPROC messageWindowProcedure = RouteMessage;
    private static ushort classAtom;

    private readonly Channel<RawTouchFrame> touchQueue = Channel.CreateUnbounded<RawTouchFrame>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = true });
    private readonly Channel<RawMouseFrame> mouseQueue = Channel.CreateUnbounded<RawMouseFrame>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = true });
    private readonly Dictionary<nint, HidTouchParser> parsers = [];
    private readonly HashSet<nint> failedParsers = [];
    private readonly RawMouseReader mouseReader = new( );
    private readonly List<RawMouseDelta> pendingMouse = [];
    private readonly byte[] rawBuffer;
    private byte[] reportBuffer = new byte[1024];
    private readonly ManualResetEventSlim ready = new(false);
    private readonly Thread thread;
    private HWND window;
    private volatile bool hasTouchScreen;
    private volatile bool stopping;
    private bool disposed;

    internal ChannelReader<RawTouchFrame> TouchFrames => touchQueue.Reader;

    internal ChannelReader<RawMouseFrame> MouseFrames => mouseQueue.Reader;

    internal bool HasTouchScreen => hasTouchScreen;

    private RawInputCollector( )
    {
        rawBuffer = new byte[RawInputBufferCount * (sizeof(RAWINPUT) + 256)];
        thread = new Thread(Run)
        {
            Name = "LightBoard Raw Input",
            IsBackground = true,
            Priority = ThreadPriority.AboveNormal
        };
        thread.SetApartmentState(ApartmentState.STA);
    }

    internal static RawInputCollector? Start( )
    {
        if (!NativeMethods.HasRawInputDevices( ))
        {
            return null;
        }

        var collector = new RawInputCollector( );
        collector.thread.Start( );
        collector.ready.Wait( );
        if (collector.window.IsNull)
        {
            collector.Dispose( );
            return null;
        }

        return collector;
    }

    private void Run( )
    {
        try
        {
            window = CreateMessageWindow( );
            if (window.IsNull)
            {
                return;
            }

            if (!NativeMethods.RegisterRawDevices(window))
            {
                return;
            }

            WarmUp( );
            ready.Set( );
            Pump( );
        }
        catch
        {
            // 原始输入是可选增强，线程内异常降级为无原始输入，不升级为进程崩溃
        }
        finally
        {
            Cleanup( );
        }
    }

    private void WarmUp( )
    {
        foreach (var device in NativeMethods.GetTouchScreens( ))
        {
            GetParser(device);
        }

        UpdateTouchActive( );
    }

    private void Pump( )
    {
        while (!stopping && NativeMethods.TryGetMessage(window, out var msg))
        {
            if (msg.message == NativeMethods.WmQuit)
            {
                return;
            }

            if (msg.message == WmInputDeviceChange)
            {
                HandleDeviceChange(new HANDLE(msg.lParam.Value));
                continue;
            }

            NativeMethods.DispatchMessage(msg);
        }
    }

    private void HandleDeviceChange(HANDLE device)
    {
        var key = (nint) device.Value;
        if (parsers.Remove(key, out var parser))
        {
            parser.Dispose( );
        }

        failedParsers.Remove(key);
        mouseReader.Reset( );
        GetParser(device);
        UpdateTouchActive( );
        touchQueue.Writer.TryWrite(new RawTouchFrame(key, Stopwatch.GetTimestamp( ), []));
    }

    private void UpdateTouchActive( )
    {
        hasTouchScreen = parsers.Count > 0;
    }

    private void Cleanup( )
    {
        if (!window.IsNull)
        {
            NativeMethods.UnregisterRawDevices( );
            NativeMethods.DestroyWindow(window);
            windows.Remove(window, out _);
            window = HWND.Null;
        }

        foreach (var parser in parsers.Values)
        {
            parser.Dispose( );
        }

        parsers.Clear( );
        failedParsers.Clear( );
        hasTouchScreen = false;
        touchQueue.Writer.TryComplete( );
        mouseQueue.Writer.TryComplete( );
        ready.Set( );
    }

    private static LRESULT RouteMessage(HWND hwnd, uint message, WPARAM wParam, LPARAM lParam)
    {
        if (windows.TryGetValue(hwnd, out var collector))
        {
            return collector.OnWindowMessage(hwnd, message, wParam, lParam);
        }

        return NativeMethods.DefWindowProc(hwnd, message, wParam, lParam);
    }

    private HWND CreateMessageWindow( )
    {
        lock (classGate)
        {
            if (classAtom == 0)
            {
                classAtom = NativeMethods.RegisterWindowClass(WindowClassName, messageWindowProcedure);
            }
        }

        if (classAtom == 0)
        {
            return HWND.Null;
        }

        var window = NativeMethods.CreateMessageOnlyWindow(WindowClassName);
        if (!window.IsNull)
        {
            windows[window] = this;
        }

        return window;
    }

    public void Dispose( )
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        stopping = true;
        if (!window.IsNull)
        {
            NativeMethods.PostQuit(window);
        }

        if (thread.IsAlive && thread != Thread.CurrentThread)
        {
            thread.Join( );
        }

        ready.Dispose( );
    }
}
