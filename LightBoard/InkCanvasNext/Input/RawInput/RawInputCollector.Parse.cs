#pragma warning disable CA2000

using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using Windows.Win32.Foundation;
using Windows.Win32.UI.Input;

using InkCanvasNext.RawInput;

namespace InkCanvasNext;

internal sealed unsafe partial class RawInputCollector
{
    private const uint MaxHidReportSize = 65536;

    private LRESULT OnWindowMessage(HWND hwnd, uint message, WPARAM wParam, LPARAM lParam)
    {
        if (message != WmInput)
        {
            return NativeMethods.DefWindowProc(hwnd, message, wParam, lParam);
        }

        pendingMouse.Clear( );
        ReadCurrent(lParam);
        DrainRawInput( );
        if (pendingMouse.Count > 0)
        {
            mouseQueue.Writer.TryWrite(new RawMouseFrame([.. pendingMouse]));
        }

        // 前台输入（RIM_INPUT）要求交给 DefWindowProc 完成系统清理
        if (wParam.Value == 0)
        {
            NativeMethods.DefWindowProc(hwnd, message, wParam, lParam);
        }

        return new LRESULT(0);
    }

    // GetMessage 已从原始输入队列取走当前事件，GetRawInputBuffer 只能读到后续事件
    private void ReadCurrent(LPARAM lParam)
    {
        fixed (byte* pRaw = rawBuffer)
        {
            if (NativeMethods.TryReadRawInput(lParam, pRaw, (uint) rawBuffer.Length))
            {
                ProcessRaw((RAWINPUT*) pRaw);
            }
        }
    }

    private void DrainRawInput( )
    {
        fixed (byte* pRaw = rawBuffer)
        {
            var size = (uint) rawBuffer.Length;
            var entries = MemoryMarshal.CreateSpan(
                ref Unsafe.As<byte, RAWINPUT>(ref rawBuffer[0]),
                rawBuffer.Length / sizeof(RAWINPUT));
            var count = NativeMethods.ReadRawInputBuffer(entries, ref size);
            if (count is 0 or uint.MaxValue)
            {
                return;
            }

            var end = pRaw + rawBuffer.Length;
            var current = (RAWINPUT*) pRaw;
            for (uint i = 0; i < count; i++)
            {
                if ((byte*) current + sizeof(RAWINPUTHEADER) > end)
                {
                    return;
                }

                var blockSize = current->header.dwSize;
                if (blockSize < sizeof(RAWINPUTHEADER) || (byte*) current + blockSize > end)
                {
                    return;
                }

                ProcessRaw(current);
                // 与 NEXTRAWINPUTBLOCK 一致，按本机指针宽度向上取整块边界
                var alignment = (nuint) sizeof(nint);
                var next = (nuint) ((byte*) current + blockSize);
                current = (RAWINPUT*) ((next + alignment - 1) & ~(alignment - 1));
            }
        }
    }

    private void ProcessRaw(RAWINPUT* raw)
    {
        if (raw->header.dwType == 0)
        {
            ParseMouse(raw->header.hDevice, &raw->data.mouse);
        }
        else if (raw->header.dwType == 2)
        {
            ParseHid(raw->header.hDevice, &raw->data.hid);
        }
    }

    private void ParseMouse(HANDLE device, RAWMOUSE* mouse)
    {
        if (mouseReader.TryRead(device, mouse, Stopwatch.GetTimestamp( ), out var delta))
        {
            pendingMouse.Add(delta);
        }
    }

    private void ParseHid(HANDLE device, RAWHID* hid)
    {
        var parser = GetParser(device);
        if (parser is null || hid->dwSizeHid == 0 || hid->dwSizeHid > MaxHidReportSize)
        {
            return;
        }

        if (hid->dwSizeHid > (uint) reportBuffer.Length)
        {
            Array.Resize(ref reportBuffer, (int) hid->dwSizeHid);
        }

        var timestamp = Stopwatch.GetTimestamp( );
        var key = (nint) device.Value;
        var data = (byte*) &hid->bRawData;
        fixed (byte* pReport = reportBuffer)
        {
            for (uint i = 0; i < hid->dwCount; i++)
            {
                var report = data + i * hid->dwSizeHid;
                Buffer.MemoryCopy(report, pReport, reportBuffer.Length, hid->dwSizeHid);
                if (parser.TryParse(key, reportBuffer, hid->dwSizeHid, timestamp, out var frame))
                {
                    touchQueue.Writer.TryWrite(frame);
                }
            }
        }
    }

    private HidTouchParser? GetParser(HANDLE device)
    {
        var key = (nint) device.Value;
        if (parsers.TryGetValue(key, out var exists))
        {
            return exists;
        }

        if (failedParsers.Contains(key))
        {
            return null;
        }

        var parser = HidTouchParser.TryCreate(device);
        if (parser is null)
        {
            failedParsers.Add(key);
            return null;
        }

        parsers[key] = parser;
        UpdateTouchActive( );
        return parser;
    }
}
