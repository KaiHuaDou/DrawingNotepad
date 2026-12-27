using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace InkCanvasNext;

/// <summary>
/// 触摸事件采样点收集：按事件顺序展开中间点与当前点并携带压力，忽略连续重复坐标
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

    internal static void Append(List<StylusPoint> samples, TouchEventArgs e, InkCanvas canvas)
    {
        foreach (var point in e.GetIntermediateTouchPoints(canvas))
        {
            Append(samples, point.Position, InkCanvasNext.DefaultPressure);
        }

        Append(samples, e.GetTouchPoint(canvas).Position, PressureOf(e.TouchDevice));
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
