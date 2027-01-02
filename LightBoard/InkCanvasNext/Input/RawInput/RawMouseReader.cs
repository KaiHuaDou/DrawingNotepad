using System;
using System.Collections.Generic;
using System.Windows;

using Windows.Win32.Foundation;
using Windows.Win32.UI.Input;

using InkCanvasNext.RawInput;

namespace InkCanvasNext;

/// <summary>
/// 把 RAWMOUSE 报告换算成一次相对位移
/// </summary>
internal sealed unsafe class RawMouseReader
{
    private readonly Dictionary<nint, Point> lastAbsolute = [];

    internal bool TryRead(HANDLE device, RAWMOUSE* mouse, long timestamp, out RawMouseDelta delta)
    {
        delta = default;
        if ((mouse->usFlags & MOUSE_STATE.MOUSE_ATTRIBUTES_CHANGED) != 0)
        {
            return false;
        }

        var key = (nint) device.Value;
        var dx = mouse->lLastX;
        var dy = mouse->lLastY;

        if ((mouse->usFlags & MOUSE_STATE.MOUSE_MOVE_ABSOLUTE) != 0)
        {
            var rect = (mouse->usFlags & MOUSE_STATE.MOUSE_VIRTUAL_DESKTOP) != 0
                ? NativeMethods.VirtualScreenPixels
                : NativeMethods.PrimaryScreenPixels;
            var x = rect.X + (double) mouse->lLastX / ushort.MaxValue * rect.Width;
            var y = rect.Y + (double) mouse->lLastY / ushort.MaxValue * rect.Height;
            var previous = lastAbsolute.GetValueOrDefault(key, new Point(x, y));
            lastAbsolute[key] = new Point(x, y);
            dx = (int) Math.Round(x - previous.X);
            dy = (int) Math.Round(y - previous.Y);
        }

        if (dx == 0 && dy == 0)
        {
            return false;
        }

        delta = new RawMouseDelta(dx, dy, timestamp);
        return true;
    }

    internal void Reset( )
    {
        lastAbsolute.Clear( );
    }
}
