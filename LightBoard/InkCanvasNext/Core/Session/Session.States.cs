using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace InkCanvasNext;

internal sealed class SessionPointer
{
    internal PrimaryPointer? Primary { get; set; }

    // 未起笔阶段累积的采样点，激活自绘笔画时按顺序成为笔画开头
    internal List<StylusPoint>? PrimarySamples { get; set; }

    // 该笔画的采样点是否来自设备压力
    internal bool UsesDevicePressure { get; set; }
}

internal sealed class PrimaryState
{
    internal bool CustomPipeline { get; set; }

    internal bool StampArmed { get; set; }

    internal ShapeDraft? Shape { get; set; }
}

internal sealed class PrimaryPointer
{
    internal StrokeVisual? Stroke { get; set; }
}

internal sealed class ShapeDraft
{
    internal int PointerId { get; init; }

    internal Point Start { get; set; }

    internal Point End { get; set; }

    internal ShapeKind Kind { get; init; }
}

internal sealed class EraseState
{
    internal List<TouchContact> PalmCluster { get; } = [];

    internal bool AreaEraseUsed { get; set; }

    internal bool AreaEraseCycle { get; set; }

    internal int AreaClusterSignature { get; set; }

    internal int FingerClusterSignature { get; set; }

    internal long AreaCycleStart { get; set; }

    internal double FrozenPalmDiameter { get; set; }

    internal bool SingleGroup { get; set; }

    internal bool ToolMismatch { get; set; }

    internal void BeginAreaEraseCycle( )
    {
        AreaEraseCycle = true;
        AreaEraseUsed = true;
        AreaCycleStart = Stopwatch.GetTimestamp( );
        FrozenPalmDiameter = 0;
    }

    internal void EndAreaEraseCycle( )
    {
        AreaEraseCycle = false;
        AreaClusterSignature = 0;
        FingerClusterSignature = 0;
        FrozenPalmDiameter = 0;
    }

    /// <summary>
    /// 以最后落下的手掌触点为种子求连通簇：两掌相距较远时橡皮跟随新落下的手掌，
    /// 不会被拉到两掌中间，也不会按两只手掌的并集放大直径
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    internal void BuildPalmCluster(OrderedDictionary<int, TouchContact> contacts, double mergeDistance2)
    {
        PalmCluster.Clear( );

        TouchContact? seed = null;
        foreach (var contact in contacts.Values)
        {
            if (contact.IsPalm)
            {
                seed = contact;
            }
        }

        if (seed is null)
        {
            return;
        }

        PalmCluster.Add(seed.Value);

        var changed = true;
        while (changed)
        {
            changed = false;

            foreach (var contact in contacts.Values)
            {
                if (!contact.IsPalm || ClusterContains(contact.Device))
                {
                    continue;
                }

                foreach (var member in PalmCluster)
                {
                    if (Geometry2D.Distance2(member.Position, contact.Position) > mergeDistance2)
                    {
                        continue;
                    }

                    PalmCluster.Add(contact);
                    changed = true;
                    break;
                }
            }
        }
    }

    /// <summary>
    /// 面积直径与包络直径取较大者，再夹在最小直径与橡皮上限之间；
    /// 周期开始后的调整窗口内可按面积调整，此后固定
    /// </summary>
    internal double ResolvePalmDiameter(in PalmGeometry geometry, int adjustDurationMs)
    {
        var adjusting = Stopwatch.GetElapsedTime(AreaCycleStart).TotalMilliseconds <= adjustDurationMs;

        if (adjusting || FrozenPalmDiameter <= 0)
        {
            FrozenPalmDiameter = geometry.RawDiameter;
        }

        return FrozenPalmDiameter;
    }

    private bool ClusterContains(TouchDevice device)
    {
        foreach (var contact in PalmCluster)
        {
            if (contact.Device == device)
            {
                return true;
            }
        }

        return false;
    }
}

internal sealed class ViewTransformState
{
    internal Point PanPoint0 { get; set; }

    internal Point PanZoomAnchor { get; set; }

    internal double InitialScale { get; set; } = 1.0;

    internal double PinchDistance0 { get; set; }

    internal Vector PanDisplacement { get; set; }

    internal ViewLockKind LockKind { get; set; }

    internal OneEuroFilter SpanFilter { get; set; } = OneEuroFilter.Start(0);

    internal void Reset( )
    {
        PanPoint0 = default;
        PanZoomAnchor = default;
        InitialScale = 1.0;
        PinchDistance0 = 0;
        PanDisplacement = default;
        LockKind = ViewLockKind.None;
        SpanFilter = OneEuroFilter.Start(0);
    }
}
