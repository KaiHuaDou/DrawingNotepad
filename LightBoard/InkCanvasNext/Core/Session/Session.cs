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

internal enum SessionState : byte
{
    None,
    PrimaryPending,
    PrimaryActive,
    LineErasePending,
    LineEraseActive,
    AreaErasePending,
    AreaEraseActive,
    ErasePalmActive,
    View,
    Selection
}

/// <summary>
/// 会话位置：名义状态加派生行为、阶段与擦除来源
/// </summary>
internal readonly record struct SessionPosition
{
    internal SessionState State { get; }

    internal SessionPosition(SessionState state)
    {
        State = state;
    }

    internal BehaviorKind Kind => State switch
    {
        SessionState.PrimaryPending or SessionState.PrimaryActive => BehaviorKind.Primary,
        SessionState.LineErasePending or SessionState.LineEraseActive
            or SessionState.AreaErasePending or SessionState.AreaEraseActive
            or SessionState.ErasePalmActive => BehaviorKind.Erase,
        SessionState.View => BehaviorKind.ViewTransform,
        SessionState.Selection => BehaviorKind.SelectionTransform,
        _ => default,
    };

    internal SessionPhase Phase => State is SessionState.PrimaryPending
        or SessionState.LineErasePending or SessionState.AreaErasePending
        ? SessionPhase.Pending
        : SessionPhase.Active;

    internal EraseSource? Source => State switch
    {
        SessionState.LineErasePending or SessionState.LineEraseActive
            or SessionState.AreaErasePending or SessionState.AreaEraseActive => EraseSource.Tool,
        SessionState.ErasePalmActive => EraseSource.Palm,
        _ => null,
    };

    internal bool IsPalmErase => State == SessionState.ErasePalmActive;

    internal bool IsLineErase => State is SessionState.LineErasePending or SessionState.LineEraseActive;

    internal bool IsAreaErase => State is SessionState.AreaErasePending or SessionState.AreaEraseActive;

    internal bool IsToolErase => IsLineErase || IsAreaErase;

    internal bool IsPending => State is SessionState.PrimaryPending
        or SessionState.LineErasePending or SessionState.AreaErasePending;

    internal bool AreaEraseHost => Kind == BehaviorKind.Primary || IsAreaErase;

    internal ResourceClaim Claim => Kind switch
    {
        BehaviorKind.Primary or BehaviorKind.Erase => ResourceClaim.InkWrite,
        BehaviorKind.ViewTransform => ResourceClaim.View,
        BehaviorKind.SelectionTransform => ResourceClaim.Selection,
        _ => ResourceClaim.None,
    };

}

internal sealed partial class InputSession
{
    internal SessionPosition Position { get; set; }

    internal ToolSnapshot Tool { get; set; }

    internal bool ReadOnly { get; set; }

    internal BehaviorKind Kind => Position.Kind;

    internal SessionPhase Phase => Position.Phase;

    internal SessionTraits Traits => new(
        BlocksNativeInput: BlocksNativeInput,
        OverridesEditing: OverridesEditing,
        PalmErase: Position.IsPalmErase,
        AreaEraseHost: AreaEraseHost);

    internal bool HandlesEvent
        => BlocksNativeInput
        || UsesEraserCycle(this)
        || (!ReadOnly && Tool.IsStamp && Kind == BehaviorKind.Primary);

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

    internal bool HasArmedStamp
    {
        get
        {
            foreach (var pointer in Pointers.Values)
            {
                if (pointer.StampArmed)
                {
                    return true;
                }
            }

            return false;
        }
    }

    internal static bool UsesEraserCycle(InputSession? session)
    {
        return session is not null && (session.Position.IsPalmErase || session.Position.IsAreaErase);
    }

    internal void ArmStamp( )
    {
        foreach (var pointer in Pointers.Values)
        {
            pointer.StampArmed = true;
        }
    }

    internal void ClearStampArmed( )
    {
        foreach (var pointer in Pointers.Values)
        {
            pointer.StampArmed = false;
        }
    }

    internal void CaptureAll(UIElement canvas)
    {
        foreach (var contact in Contacts.Values)
        {
            contact.Device.Capture(canvas);
        }
    }
}
