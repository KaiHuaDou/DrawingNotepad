using System;
using System.Collections.Generic;
using System.Windows;

namespace InkCanvasNext;

internal enum BehaviorKind : byte
{
    Primary,
    Erase,
    ViewTransform,
    SelectionTransform
}

internal enum SessionPhase : byte
{
    Pending,
    Active
}

internal enum EraseSource : byte
{
    Tool,
    Palm
}

internal enum ViewLockKind : byte
{
    None,
    Irreversible,
    Recoverable
}

[Flags]
internal enum ResourceClaim : byte
{
    None = 0,
    View = 1,
    Selection = 2,
    InkWrite = 4
}

internal sealed class InputSession
{
    internal BehaviorKind Kind { get; set; }

    internal SessionPhase Phase { get; set; }

    internal List<int> Pointers { get; } = [];

    internal PrimaryState? Primary { get; set; }

    internal EraseState? Erase { get; set; }
}

internal sealed class PrimaryState
{
    internal bool CustomPipeline { get; set; }

    internal bool StampArmed { get; set; }

    internal ShapeDraft? Shape { get; set; }

    internal Dictionary<int, PrimaryPointer> Pointers { get; } = [];
}

internal sealed class PrimaryPointer
{
    internal bool Native { get; set; }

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
    internal EraseSource Source { get; set; }

    internal List<TouchContact> PalmCluster { get; } = [];

    internal bool AreaEraseUsed { get; set; }

    internal bool AreaEraseCycle { get; set; }

    internal int AreaClusterSignature { get; set; }

    internal long AreaCycleStart { get; set; }

    internal double FrozenPalmDiameter { get; set; }
}
