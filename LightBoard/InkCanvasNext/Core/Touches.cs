using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace InkCanvasNext;

internal enum TouchKind
{
    Finger,
    Palm
}

/// <summary>
/// 触点：位置取根可视坐标，尺寸取 TouchPoint.Size（视口 DIP）；
/// Kind 由尺寸通道在按下时分类，无法上报有效尺寸的设备始终为 Finger；
/// DownPosition、DownTick 与 MaxMove2 记录按下位置、按下时刻与最大位移平方
/// </summary>
internal readonly record struct TouchContact(
    TouchDevice Device,
    Point Position,
    Size Size,
    TouchKind Kind,
    Point DownPosition,
    long DownTick,
    double MaxMove2)
{
    private const double UsableSizeMin = 20;
    private const double UsableSizeMax = 2000;

    internal bool IsPalm => Kind == TouchKind.Palm;

    /// <summary>
    /// 触点坐标换算到指定画布的内容坐标
    /// </summary>
    internal Point CanvasPoint(InkCanvas canvas)
    {
        return Device.GetTouchPoint(canvas).Position;
    }

    /// <summary>
    /// 触点尺寸是否落在有效范围：过小视为噪声，过大视为单位异常
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsUsableSize(Size size)
    {
        return size.Width >= UsableSizeMin
            && size.Width <= UsableSizeMax
            && size.Height >= UsableSizeMin
            && size.Height <= UsableSizeMax;
    }
}

internal static class TouchContacts
{
    private const int MaxEnvelopeContacts = 20;

    internal static (int Fingers, int Palms) CountTouches(this OrderedDictionary<int, TouchContact> contacts)
    {
        var palms = 0;
        foreach (var contact in contacts.Values)
        {
            if (contact.IsPalm)
            {
                palms++;
            }
        }

        return (contacts.Count - palms, palms);
    }

    internal static bool IsPalmTouch(this OrderedDictionary<int, TouchContact> contacts, int id)
    {
        return contacts.TryGetValue(id, out var contact) && contact.IsPalm;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    internal static double Get1stFingerDispl2(
        this OrderedDictionary<int, TouchContact> contacts,
        Dictionary<int, Point> starts)
    {
        foreach (var (id, contact) in contacts)
        {
            if (contact.IsPalm)
            {
                continue;
            }

            if (!starts.TryGetValue(id, out var start))
            {
                return 0;
            }

            return Geometry.Distance2(contact.Position, start);
        }

        return 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    internal static (Point? First, Point? Second) GetMajorTouches(this OrderedDictionary<int, TouchContact> contacts)
    {
        Point? first = null;
        Point? second = null;

        foreach (var contact in contacts.Values)
        {
            if (contact.IsPalm)
            {
                continue;
            }

            if (first is null)
            {
                first = contact.Position;
                continue;
            }

            second = contact.Position;
            break;
        }

        return (first, second);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    internal static double GetMaxDistance2(this OrderedDictionary<int, TouchContact> contacts, int fingerCount)
    {
        if (fingerCount < 2)
        {
            return 0;
        }

        Span<Point> positions = stackalloc Point[fingerCount];
        var index = 0;
        foreach (var kv in contacts)
        {
            if (kv.Value.IsPalm)
            {
                continue;
            }

            positions[index++] = kv.Value.Position;
        }

        double max = 0;
        for (var i = 0; i < fingerCount - 1; i++)
        {
            for (var j = i + 1; j < fingerCount; j++)
            {
                var d2 = Geometry.Distance2(positions[i], positions[j]);
                if (d2 > max)
                {
                    max = d2;
                }
            }
        }

        return max;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    internal static (Point C1, Point C2) GetPinchPoints(
        this OrderedDictionary<int, TouchContact> contacts,
        InkCanvas innerCanvas)
    {
        var first = default(TouchContact);
        var second = default(TouchContact);
        var found = false;

        foreach (var contact in contacts.Values)
        {
            if (contact.IsPalm)
            {
                continue;
            }

            if (!found)
            {
                first = contact;
                found = true;
                continue;
            }

            second = contact;
            break;
        }

        return (first.CanvasPoint(innerCanvas), second.CanvasPoint(innerCanvas));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
    internal static Point GetFirstCanvasPoint(
        this OrderedDictionary<int, TouchContact> contacts,
        InkCanvas innerCanvas)
    {
        foreach (var contact in contacts.Values)
        {
            if (contact.IsPalm)
            {
                continue;
            }

            return contact.CanvasPoint(innerCanvas);
        }

        return default;
    }

    /// <summary>
    /// 橡皮包络圆：视口坐标下的质心与覆盖各触点横向接触区的最大距离，半径取触点宽度的一半；
    /// 最多统计前 20 个触点，尺寸不可用的触点按零尺寸处理
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    internal static (Point Center, double Radius) GetEnvelopeCircle(
        this OrderedDictionary<int, TouchContact> contacts)
    {
        var capacity = Math.Min(contacts.Count, MaxEnvelopeContacts);
        if (capacity == 0)
        {
            return (default, 0);
        }

        Span<Point> positions = stackalloc Point[capacity];
        Span<double> radii = stackalloc double[capacity];
        double sumX = 0, sumY = 0;
        var count = 0;

        foreach (var contact in contacts.Values)
        {
            if (count == capacity)
            {
                break;
            }

            positions[count] = contact.Position;
            radii[count] = TouchContact.IsUsableSize(contact.Size)
                ? contact.Size.Width / 2
                : 0;
            sumX += contact.Position.X;
            sumY += contact.Position.Y;
            count++;
        }

        var center = new Point(sumX / count, sumY / count);

        double max = 0;
        for (var i = 0; i < count; i++)
        {
            var distance = Geometry.Distance(positions[i], center) + radii[i];
            if (distance > max)
            {
                max = distance;
            }
        }

        return (center, max);
    }

    /// <summary>
    /// 手指触点质心，内容坐标，最多统计前 20 个手指触点
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    internal static Point GetCanvasCenter(
        this OrderedDictionary<int, TouchContact> contacts,
        InkCanvas innerCanvas)
    {
        var capacity = Math.Min(contacts.Count, MaxEnvelopeContacts);
        double sumX = 0, sumY = 0;
        var count = 0;
        var visited = 0;

        foreach (var contact in contacts.Values)
        {
            if (visited == capacity)
            {
                break;
            }

            visited++;
            if (contact.IsPalm)
            {
                continue;
            }

            var pos = contact.CanvasPoint(innerCanvas);
            sumX += pos.X;
            sumY += pos.Y;
            count++;
        }

        return count == 0 ? default : new Point(sumX / count, sumY / count);
    }

    internal static int GetContactSignature(this OrderedDictionary<int, TouchContact> contacts)
    {
        var hash = unchecked(17 * 31 + contacts.Count);
        foreach (var (id, contact) in contacts)
        {
            hash = unchecked(hash * 31 + id);
            hash = unchecked(hash * 31 + (int) contact.Kind);
        }

        return hash;
    }

    /// <summary>
    /// 以间距阈值把指定触点划分为连通分量
    /// </summary>
    internal static List<List<int>> BuildContactGroups(
        this OrderedDictionary<int, TouchContact> contacts,
        IReadOnlyList<int> ids,
        double mergeDistance2)
    {
        var groups = new List<List<int>>( );
        var visited = new bool[ids.Count];

        for (var i = 0; i < ids.Count; i++)
        {
            if (visited[i])
            {
                continue;
            }

            var group = new List<int>( );
            var queue = new Queue<int>( );
            visited[i] = true;
            queue.Enqueue(i);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue( );
                group.Add(ids[current]);

                if (!contacts.TryGetValue(ids[current], out var contact))
                {
                    continue;
                }

                for (var j = 0; j < ids.Count; j++)
                {
                    if (visited[j] || !contacts.TryGetValue(ids[j], out var candidate))
                    {
                        continue;
                    }

                    if (Geometry.Distance2(contact.Position, candidate.Position) > mergeDistance2)
                    {
                        continue;
                    }

                    visited[j] = true;
                    queue.Enqueue(j);
                }
            }

            groups.Add(group);
        }

        return groups;
    }

    /// <summary>
    /// 手指触点是否构成近乎同时的落指批次：按下时刻跨度不超过窗口，
    /// 且每个手指移动均不超过位移容差
    /// </summary>
    internal static bool IsNearSimultaneous(
        this OrderedDictionary<int, TouchContact> contacts,
        int windowMs,
        double moveTolerance2)
    {
        if (windowMs <= 0)
        {
            return false;
        }

        var fingers = 0;
        var firstTick = long.MaxValue;
        var lastTick = long.MinValue;

        foreach (var contact in contacts.Values)
        {
            if (contact.IsPalm)
            {
                continue;
            }

            fingers++;
            if (contact.MaxMove2 > moveTolerance2)
            {
                return false;
            }

            firstTick = Math.Min(firstTick, contact.DownTick);
            lastTick = Math.Max(lastTick, contact.DownTick);
        }

        return fingers > 0
            && Stopwatch.GetElapsedTime(firstTick, lastTick).TotalMilliseconds <= windowMs;
    }
}
