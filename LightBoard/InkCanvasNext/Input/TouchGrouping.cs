using System.Collections.Generic;
using System.Diagnostics;

namespace InkCanvasNext;

// 落指批次的位置分组：只读触点事实，与会话、工具、视图无关，算法可替换
internal static class TouchGrouping
{
    /// <summary>
    /// 收集与指定触点近乎同时落下且未移动的非手掌触点，按落指顺序返回
    /// </summary>
    internal static List<int> CollectBatch(
        OrderedDictionary<int, TouchContact> contacts,
        int id,
        int windowMs,
        double moveTolerance2)
    {
        var batch = new List<int>( );
        if (windowMs <= 0
            || !contacts.TryGetValue(id, out var current)
            || current.IsPalm)
        {
            return batch;
        }

        foreach (var (contactId, contact) in contacts)
        {
            if (contact.IsPalm || contact.MaxMove2 > moveTolerance2)
            {
                continue;
            }

            if (Stopwatch.GetElapsedTime(contact.DownTick, current.DownTick).TotalMilliseconds <= windowMs)
            {
                batch.Add(contactId);
            }
        }

        return batch;
    }

    /// <summary>
    /// 求触点所属的批次位置组：前 N 指归入第 1 指所在组，其余取阈值内最近触点所在组；
    /// 返回同组已有触点 id，-1 表示新组
    /// </summary>
    internal static int ResolveTarget(
        OrderedDictionary<int, TouchContact> contacts,
        IReadOnlyList<int> batch,
        int id,
        double groupDistance2,
        int ignorePositionMaxFingers)
    {
        if (batch.Count < 2 || !contacts.TryGetValue(id, out var current))
        {
            return -1;
        }

        var ordinal = 0;
        for (var i = 0; i < batch.Count; i++)
        {
            if (batch[i] == id)
            {
                ordinal = i + 1;
                break;
            }
        }

        if (ordinal == 0)
        {
            return -1;
        }

        if (ordinal <= ignorePositionMaxFingers)
        {
            return ordinal == 1 ? -1 : batch[0];
        }

        var target = -1;
        var best = double.MaxValue;
        for (var i = 0; i < batch.Count; i++)
        {
            var peerId = batch[i];
            if (peerId == id || !contacts.TryGetValue(peerId, out var peer))
            {
                continue;
            }

            var distance2 = Geometry2D.Distance2(current.Position, peer.Position);
            if (distance2 > groupDistance2 || distance2 >= best)
            {
                continue;
            }

            best = distance2;
            target = peerId;
        }

        return target;
    }
}
