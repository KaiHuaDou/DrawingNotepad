using System;
using System.Collections.Generic;
using System.Diagnostics;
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

/// <summary>
/// 会话位置：行为类型 + 阶段 + 擦除来源；Source 仅在 Erase 位置有值
/// </summary>
internal readonly record struct SessionPosition
{
    internal BehaviorKind Kind { get; private init; }

    internal SessionPhase Phase { get; private init; }

    internal EraseSource? Source { get; private init; }

    internal bool IsPalmErase => Kind == BehaviorKind.Erase && Source == EraseSource.Palm;

    internal bool IsToolErase => Kind == BehaviorKind.Erase && Source == EraseSource.Tool;

    internal bool AreaEraseHost => Kind == BehaviorKind.Primary || IsToolErase;

    internal ResourceClaim Claim => Kind switch
    {
        BehaviorKind.Primary or BehaviorKind.Erase => ResourceClaim.InkWrite,
        BehaviorKind.ViewTransform => ResourceClaim.View,
        BehaviorKind.SelectionTransform => ResourceClaim.Selection,
        _ => ResourceClaim.None,
    };

    internal static SessionPosition Primary(SessionPhase phase)
    {
        return new( ) { Kind = BehaviorKind.Primary, Phase = phase };
    }

    internal static SessionPosition Erase(SessionPhase phase, EraseSource source)
    {
        return new( ) { Kind = BehaviorKind.Erase, Phase = phase, Source = source };
    }

    internal static SessionPosition ViewActive { get; } =
        new( ) { Kind = BehaviorKind.ViewTransform, Phase = SessionPhase.Active };

    internal static SessionPosition SelectionActive { get; } =
        new( ) { Kind = BehaviorKind.SelectionTransform, Phase = SessionPhase.Active };
}

internal sealed class InputSession
{
    internal SessionPosition Position { get; set; }

    internal BehaviorKind Kind => Position.Kind;

    internal SessionPhase Phase => Position.Phase;

    internal SessionTraits Traits => new(
        BlocksNativeInput: BlocksNativeInput,
        OverridesEditing: OverridesEditing,
        PalmErase: Position.IsPalmErase,
        AreaEraseHost: AreaEraseHost);

    internal bool BlocksNativeInput
        => Position.Kind == BehaviorKind.ViewTransform
        || Position.Kind == BehaviorKind.SelectionTransform
        || (Position.Kind == BehaviorKind.Primary && Primary is { CustomPipeline: true });

    internal bool OverridesEditing
        => Position.Kind == BehaviorKind.ViewTransform
        || (Position.Kind == BehaviorKind.Primary && Primary is { CustomPipeline: true })
        || (Position.IsPalmErase && Position.Phase == SessionPhase.Active);

    internal bool AreaEraseHost => Position.AreaEraseHost;

    internal bool HasPrimaryVisual
    {
        get
        {
            foreach (var pointer in Pointers.Values)
            {
                if (pointer.Primary?.Stroke is not null)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// 本会话拥有的触点快照，按触点落下顺序排列；与全局触点事实表在输入层同步
    /// </summary>
    internal OrderedDictionary<int, TouchContact> Contacts { get; } = [with(20)];

    /// <summary>
    /// 本会话拥有的指针及其输出
    /// </summary>
    internal OrderedDictionary<int, SessionPointer> Pointers { get; } = [with(20)];

    internal PrimaryState? Primary { get; set; }

    internal EraseState? Erase { get; set; }

    internal ViewTransformState? View { get; set; }

    internal Eraser? Eraser { get; set; }

    internal void AddPointer(int id, TouchContact contact)
    {
        Contacts[id] = contact;
        Pointers[id] = new SessionPointer( );
    }

    internal void UpdateContact(int id, TouchContact contact)
    {
        if (Contacts.ContainsKey(id))
        {
            Contacts[id] = contact;
        }
    }

    internal bool RemovePointer(int id)
    {
        Contacts.Remove(id);
        return Pointers.Remove(id);
    }

    internal bool ContainsPointer(int id)
    {
        return Pointers.ContainsKey(id);
    }

    internal bool TryGetPointer(int id, out SessionPointer pointer)
    {
        return Pointers.TryGetValue(id, out pointer!);
    }

    internal List<int> SnapshotPointerIds( )
    {
        return [.. Pointers.Keys];
    }

    internal void BeginPalmEraseLifetime(EraseState erase)
    {
        var hasPalm = false;
        foreach (var contact in Contacts.Values)
        {
            if (!contact.IsPalm)
            {
                continue;
            }

            hasPalm = true;
            break;
        }

        erase.AreaEraseUsed = hasPalm;
        if (hasPalm)
        {
            erase.BeginAreaEraseCycle( );
        }
        else
        {
            erase.EndAreaEraseCycle( );
        }
    }

    internal void ResetPalmEraseLifetime( )
    {
        if (Erase is not { } erase)
        {
            return;
        }

        erase.AreaEraseUsed = false;
        erase.EndAreaEraseCycle( );
    }

    internal void ResetPalmState( )
    {
        Erase?.PalmCluster.Clear( );
        ResetPalmEraseLifetime( );
    }
}

internal sealed class SessionPointer
{
    internal PrimaryPointer? Primary { get; set; }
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
}

internal sealed class ViewTransformState
{
    internal Point PanPoint0 { get; set; }

    internal Point PanZoomAnchor { get; set; }

    internal double InitialScale { get; set; } = 1.0;

    internal double PinchDistance0 { get; set; }

    internal Vector PanDisplacement { get; set; }

    internal ViewLockKind LockKind { get; set; }

    internal void Reset( )
    {
        PanPoint0 = default;
        PanZoomAnchor = default;
        InitialScale = 1.0;
        PinchDistance0 = 0;
        PanDisplacement = default;
        LockKind = ViewLockKind.None;
    }
}
