using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private readonly SessionManager sessions = new( );

    internal bool HasSession => sessions.Count > 0;

    /// <summary>
    /// 内容平移会改动手势基线，只在没有会话时执行
    /// </summary>
    internal bool CanRebase => sessions.Count == 0;

    /// <summary>
    /// 是否有输入序列在途：存在会话，或原生墨迹画布持有笔捕获
    /// </summary>
    public bool IsGestureActive => sessions.Count > 0 || InnerCanvas.IsStylusCaptured;

    internal bool IsSelectionSession => sessions.SelectionOwner is not null;

    /// <summary>
    /// 当前工具快照，工具差异判定的唯一读取入口
    /// </summary>
    internal ToolSnapshot Snapshot => new(DrawingAttributes.Mode, DrawingAttributes.ShapeKind, DrawingAttributes.Stamp, IsReadOnly);

    internal InputSession? SelectionSession => sessions.SelectionOwner;

    /// <summary>
    /// 屏幕/外部视图写入时通知当前所有视口与选区会话重建基线
    /// </summary>
    private void OnExternalViewChanged( )
    {
        foreach (var session in sessions.Snapshot( ))
        {
            if (session.Position.Kind == BehaviorKind.ViewTransform)
            {
                RebaseViewGesture(session);
            }
            else if (session.Position.Kind == BehaviorKind.SelectionTransform)
            {
                RebaseSelectionGesture( );
            }
        }
    }

    /// <summary>
    /// 多会话迁移入口：对每个在册会话按自身联系人集合重算目标位置
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void UpdateSessions( )
    {
        var snapshot = sessions.Snapshot( );
        foreach (var session in snapshot)
        {
            if (!sessions.Contains(session))
            {
                continue;
            }

            UpdateSession(session);
        }

        CoalescePalmEraseSessions( );
        CoalesceToolEraseSessions( );
    }

    /// <summary>
    /// 擦除工具达到掌擦触点数后，按触点总数合并各组并按掌擦接管
    /// </summary>
    private void CoalesceToolEraseSessions( )
    {
        if (!Snapshot.IsErase)
        {
            return;
        }

        var eraseSessions = sessions.All
            .Where(session => session.Position.Kind == BehaviorKind.Erase
                && session.Position.Source == EraseSource.Tool)
            .ToArray( );
        if (eraseSessions.Length < 2)
        {
            return;
        }

        var fingers = eraseSessions.Sum(session => session.Contacts.CountTouches( ).Fingers);
        if (fingers < options.PalmEraseFingers)
        {
            return;
        }

        var positions = eraseSessions.SelectMany(session => session.Contacts.Values)
            .Select(contact => contact.Position)
            .ToArray( );
        var spread = false;
        for (var i = 0; i < positions.Length - 1 && !spread; i++)
        {
            for (var j = i + 1; j < positions.Length; j++)
            {
                if (Geometry.Distance2(positions[i], positions[j]) > options.TouchSpacingThreshold2)
                {
                    spread = true;
                    break;
                }
            }
        }

        if (!spread || !AreNearSimultaneous(eraseSessions))
        {
            return;
        }

        var target = eraseSessions[0];
        foreach (var other in eraseSessions.Skip(1))
        {
            foreach (var id in other.SnapshotPointerIds( ))
            {
                if (touches.TryGetValue(id, out var contact))
                {
                    sessions.AttachPointer(target, id, contact);
                }

                other.RemovePointer(id);
            }

            other.Eraser?.End( );
            SealEraseBatch(other);
            ReleaseSessionEraser(other);
            sessions.Remove(other);
        }

        if (target.Erase is { } erase)
        {
            erase.SingleGroup = true;
        }

        ApplyTarget(target, SessionPosition.Erase(SessionPhase.Active, EraseSource.Palm));
    }

    private bool AreNearSimultaneous(InputSession[] eraseSessions)
    {
        var window = options.SimultaneousTouchWindow;
        if (window <= 0)
        {
            return false;
        }

        var fingers = 0;
        var firstTick = long.MaxValue;
        var lastTick = long.MinValue;
        foreach (var session in eraseSessions)
        {
            foreach (var contact in session.Contacts.Values)
            {
                if (contact.IsPalm)
                {
                    continue;
                }

                fingers++;
                if (contact.MaxMove2 > options.SimultaneousTouchMoveTolerance2)
                {
                    return false;
                }

                firstTick = Math.Min(firstTick, contact.DownTick);
                lastTick = Math.Max(lastTick, contact.DownTick);
            }
        }

        return fingers > 0
            && Stopwatch.GetElapsedTime(firstTick, lastTick).TotalMilliseconds <= window;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void UpdateSession(InputSession session)
    {
        if (session.Contacts.Count == 0)
        {
            Transition(session, null);
            return;
        }

        var contacts = session.Contacts;
        var (count, palmCount) = contacts.CountTouches( );
        var tool = Snapshot;
        var allOutside = session.Position.Kind == BehaviorKind.SelectionTransform
            && selection.AllContactsOutside(contacts);

        if (SessionRules.IsPalmTakeover(session.Position, count, palmCount, tool.EraseByPalm, allOutside))
        {
            ApplyTarget(session, SessionPosition.Erase(SessionPhase.Active, EraseSource.Palm));
            return;
        }

        var d2 = contacts.GetMaxDistance2(count);
        var l2 = options.TouchSpacingThreshold2;
        var c2 = options.TouchDisplacementThreshold2;
        var x2 = contacts.Get1stFingerDispl2(touchStarts);
        var simultaneous = contacts.IsNearSimultaneous(options.SimultaneousTouchWindow, options.SimultaneousTouchMoveTolerance2);
        var multiDrawFromDrawOnly = options.MultiDrawFromDrawOnly;
        var viewTransformEnabled = options.ViewTransformEnabled;
        var canEnterMultiDraw = tool.AllowsMultiDraw
            && (!multiDrawFromDrawOnly
                || (session.Position.Kind == BehaviorKind.Primary && session.Position.Phase == SessionPhase.Active));
        var palm = tool.EraseByPalm && count >= options.PalmEraseFingers;
        var (selectionAllInside, selectionMixed) = tool.IsSelectionEntry && count >= 2
            ? selection.ClassifyTouches(contacts)
            : (false, false);
        var selectionAllOutside = !selectionAllInside && !selectionMixed;
        var target = session.Position.Kind switch
        {
            BehaviorKind.Primary => SessionRules.ReconcilePrimary(
                                session,
                                count,
                                d2,
                                l2,
                                c2,
                                x2,
                                palm,
                                simultaneous,
                                canEnterMultiDraw,
                                multiDrawFromDrawOnly,
                                viewTransformEnabled,
                                tool),
            BehaviorKind.Erase => SessionRules.ReconcileErase(
                                session,
                                count,
                                contacts.Count,
                                d2,
                                l2,
                                c2,
                                x2,
                                palm,
                                simultaneous,
                                canEnterMultiDraw,
                                multiDrawFromDrawOnly,
                                EraserCommitted,
                                viewTransformEnabled,
                                tool),
            BehaviorKind.ViewTransform => SessionRules.ReconcileView(
                                count,
                                d2,
                                l2,
                                palm,
                                simultaneous,
                                tool),
            BehaviorKind.SelectionTransform => SessionRules.ReconcileSelection(
                                count,
                                d2,
                                l2,
                                selectionMixed,
                                selectionAllOutside,
                                palm,
                                simultaneous,
                                canEnterMultiDraw,
                                IsPathGesture,
                                viewTransformEnabled),
            _ => null,
        };
        ApplyTarget(session, target);
    }

    private void ApplyTarget(InputSession session, SessionPosition? target)
    {
        if (target is null)
        {
            Transition(session, null);
            return;
        }

        if (session.Position == target.Value)
        {
            return;
        }

        if (sessions.HasExclusiveConflict(session, target.Value))
        {
            return;
        }

        Transition(session, target);
    }

    /// <summary>
    /// 把当前所有行为的在途输出提交为完整单元
    /// </summary>
    private void FlushCurrent( )
    {
        var snapshot = sessions.Snapshot( );
        foreach (var session in snapshot)
        {
            if (sessions.Contains(session))
            {
                FlushSession(session);
            }
        }
    }

    private void FlushSession(InputSession current)
    {
        switch (current.Position.Kind)
        {
            case BehaviorKind.Primary:
                FlushPrimary(current);
                break;
            case BehaviorKind.Erase:
                EndEraserCycle(current);
                break;
            case BehaviorKind.SelectionTransform:
                EndSelectionTouch( );
                break;
        }
    }

    private void FlushPrimary(InputSession current)
    {
        if (current.Primary is { CustomPipeline: true })
        {
            current.EndPrimaryPointers(InnerCanvas.Strokes);
        }
    }

    private void DispatchMove(InputSession current, TouchEventArgs e)
    {
        if (!sessions.Contains(current))
        {
            return;
        }

        switch (current.Position.Kind)
        {
            case BehaviorKind.Primary:
                UpdateShapeIfActive(current, e);
                UpdateLaserIfActive(e);
                if (current.Position.Phase == SessionPhase.Pending)
                {
                    if (Snapshot.IsInk)
                    {
                        current.AppendPrimarySamples(e.TouchDevice.Id, e, InnerCanvas);
                    }

                    UpdateSession(current);
                }
                else if (current.ContinueStroke(e.TouchDevice.Id, e, InnerCanvas))
                {
                    e.Handled = true;
                }

                break;

            case BehaviorKind.Erase:
                if (current.Position.Phase == SessionPhase.Pending)
                {
                    UpdateSession(current);
                }

                break;

            case BehaviorKind.ViewTransform:
                UpdateViewTransform(current, e.Timestamp);
                break;

            case BehaviorKind.SelectionTransform:
                UpdateSelectionTouch( );
                break;
        }
    }
}
