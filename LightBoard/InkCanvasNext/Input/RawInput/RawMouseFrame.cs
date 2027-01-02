using System;
using System.Collections.Generic;
using System.Windows;

namespace InkCanvasNext;

/// <summary>
/// Raw Input 鼠标单次相对位移
/// </summary>
internal readonly record struct RawMouseDelta(int X, int Y, long Timestamp);

/// <summary>
/// 一次渲染帧内累积的鼠标原始位移
/// </summary>
internal readonly record struct RawMouseFrame(RawMouseDelta[] Deltas);

/// <summary>
/// 按鼠标原始位移的方向分布把系统光标首尾位移分配到高频采样点，末点精确落在终点
/// </summary>
internal static class RawMousePath
{
    internal static List<Point> Distribute(IReadOnlyList<RawMouseDelta> deltas, Point start, Point end)
    {
        var result = new List<Point>(deltas.Count);
        if (deltas.Count == 0)
        {
            return result;
        }

        var lengths = new double[deltas.Count];
        var total = 0.0;
        for (var i = 0; i < deltas.Count; i++)
        {
            var delta = deltas[i];
            var length = Math.Sqrt((double) delta.X * delta.X + (double) delta.Y * delta.Y);
            lengths[i] = length;
            total += length;
        }

        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var span = Math.Sqrt(dx * dx + dy * dy);
        if (total <= 0 || span <= 0)
        {
            return result;
        }

        var scale = span / total;
        var rawDx = 0.0;
        var rawDy = 0.0;
        foreach (var delta in deltas)
        {
            rawDx += delta.X * scale;
            rawDy += delta.Y * scale;
        }

        var errX = dx - rawDx;
        var errY = dy - rawDy;
        var x = 0.0;
        var y = 0.0;
        var used = 0.0;
        for (var i = 0; i < deltas.Count; i++)
        {
            var delta = deltas[i];
            x += delta.X * scale;
            y += delta.Y * scale;
            used += lengths[i];
            var ratio = used / total;
            result.Add(new Point(start.X + x + errX * ratio, start.Y + y + errY * ratio));
        }

        result[^1] = end;
        return result;
    }
}
