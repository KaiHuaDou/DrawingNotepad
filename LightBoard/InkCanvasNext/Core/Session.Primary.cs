using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;

namespace InkCanvasNext;

internal sealed partial class InputSession
{
    /// <summary>
    /// 放弃某个指针的主操作输出，保留会话成员关系
    /// </summary>
    internal void CancelPrimaryOutput(int touchId)
    {
        if (!TryGetPointer(touchId, out var pointer))
        {
            return;
        }

        pointer.Primary?.Stroke?.Cleanup( );
        pointer.Primary = null;
    }

    internal void ClearPrimaryOutputs( )
    {
        foreach (var pointer in Pointers.Values)
        {
            pointer.Primary?.Stroke?.Cleanup( );
            pointer.Primary = null;
        }
    }

    internal void AppendPrimarySample(int touchId, Point point, float pressure, bool usesDevicePressure)
    {
        if (!TryGetPointer(touchId, out var pointer))
        {
            return;
        }

        pointer.UsesDevicePressure |= usesDevicePressure;
        TouchSamples.Append(pointer.PrimarySamples ??= [], point, pressure);
    }

    internal void AppendPrimarySamples(int touchId, TouchEventArgs e, InkCanvas canvas)
    {
        if (!TryGetPointer(touchId, out var pointer))
        {
            return;
        }

        pointer.UsesDevicePressure |= TouchSamples.UsesDevicePressure(e.TouchDevice);
        TouchSamples.Append(pointer.PrimarySamples ??= [], e, canvas);
    }

    internal void ClearPrimarySamples( )
    {
        foreach (var pointer in Pointers.Values)
        {
            pointer.PrimarySamples = null;
            pointer.UsesDevicePressure = false;
        }
    }

    internal bool ContinueStroke(int touchId, TouchEventArgs e, InkCanvas canvas)
    {
        if (!TryGetPointer(touchId, out var pointer) || pointer.Primary?.Stroke is not { } strokeVisual)
        {
            return false;
        }

        strokeVisual.AppendTouchPoints(e, canvas);
        strokeVisual.Redraw( );
        return true;
    }

    internal bool EndPrimaryPointer(int touchId, out Stroke? stroke)
    {
        stroke = null;
        if (!TryGetPointer(touchId, out var pointer) || pointer.Primary?.Stroke is not { } strokeVisual)
        {
            return false;
        }

        stroke = strokeVisual.BuildStroke( );
        strokeVisual.Cleanup( );
        pointer.Primary = null;
        return true;
    }

    internal void EndPrimaryPointers(StrokeCollection strokes)
    {
        foreach (var id in Pointers.Keys.ToArray( ))
        {
            if (EndPrimaryPointer(id, out var stroke) && stroke is not null)
            {
                strokes.Add(stroke);
            }
        }
    }
}
