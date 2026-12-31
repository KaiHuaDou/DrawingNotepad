using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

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

internal sealed partial class InputSession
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

    internal StrokeEraser? StrokeEraser { get; set; }

    internal bool AllowEraserOverlap { get; set; }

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

    internal bool IsWithinCluster(TouchContact contact, double threshold2)
    {
        foreach (var existing in Contacts.Values)
        {
            if (Geometry2D.Distance2(existing.Position, contact.Position) <= threshold2)
            {
                return true;
            }
        }

        return false;
    }

    internal bool IsPrimaryMultiEntry(SessionPosition to)
    {
        if (to.Kind != BehaviorKind.Primary || to.Phase != SessionPhase.Active)
        {
            return false;
        }

        if (Position.Kind == BehaviorKind.Primary && Position.Phase == SessionPhase.Active)
        {
            return false;
        }

        if (Position.Kind == BehaviorKind.Primary && Position.Phase == SessionPhase.Pending)
        {
            return Contacts.CountTouches( ).Fingers > 1;
        }

        return true;
    }

    internal void BeginPalmEraseLifetime( )
    {
        if (Erase is not { } erase)
        {
            return;
        }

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

    internal void ReleaseBehaviorState(BehaviorKind oldKind)
    {
        switch (oldKind)
        {
            case BehaviorKind.Primary:
                Primary = null;
                break;
            case BehaviorKind.Erase:
                Erase = null;
                break;
            case BehaviorKind.ViewTransform:
                View = null;
                break;
        }
    }

    internal void ClearBehaviorState( )
    {
        Primary = null;
        Erase = null;
        View = null;
    }

    internal void CaptureAll(UIElement canvas)
    {
        foreach (var contact in Contacts.Values)
        {
            contact.Device.Capture(canvas);
        }
    }
}
