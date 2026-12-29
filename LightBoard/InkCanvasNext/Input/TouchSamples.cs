using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace InkCanvasNext;

/// <summary>
/// 触摸事件采样点收集：WPF 原生触摸有报文点时只取报文点，其余情况取中间点与当前点，连续重复坐标只保留一个
/// </summary>
internal static class TouchSamples
{
    internal const double SamePointDistance2 = 0.0001;

    internal static float PressureOf(TouchDevice device)
    {
        return device is SyntheticTouchDevice { HasPressure: true } synthetic
            ? synthetic.Pressure
            : InkCanvasNext.DefaultPressure;
    }

    internal static bool UsesDevicePressure(TouchDevice device)
    {
        return device is SyntheticTouchDevice { HasPressure: true };
    }

    internal static void Append(List<StylusPoint> samples, TouchEventArgs e, InkCanvas canvas, bool upAtPreviousPosition = false)
    {
        Append(
            samples,
            e.GetIntermediateTouchPoints(canvas),
            e.GetTouchPoint(canvas),
            IsNativeTouch(e.TouchDevice),
            upAtPreviousPosition);
    }

    internal static void Append(
        List<StylusPoint> samples,
        IReadOnlyList<TouchPoint> intermediates,
        TouchPoint current,
        bool nativeTouch,
        bool upAtPreviousPosition)
    {
        foreach (var point in intermediates)
        {
            Append(samples, point.Position, InkCanvasNext.DefaultPressure);
        }

        if (nativeTouch && (intermediates.Count > 0 || upAtPreviousPosition))
        {
            return;
        }

        Append(samples, current.Position, PressureOf(current.TouchDevice));
    }

    // WISP 与 Pointer 的报文点来自整批 GetStylusPoints，当前点来自精度更低的位置接口
    private static bool IsNativeTouch(TouchDevice device)
    {
        return device.GetType().Assembly == typeof(TouchDevice).Assembly;
    }

    internal static void Append(List<StylusPoint> samples, Point position, float pressure)
    {
        var point = new StylusPoint(position.X, position.Y, pressure);
        if (samples.Count > 0 && Geometry.Distance2(samples[^1], point) <= SamePointDistance2)
        {
            return;
        }

        samples.Add(point);
    }
}
