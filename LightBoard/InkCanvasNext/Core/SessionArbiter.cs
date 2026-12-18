using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private readonly SessionManager sessions = new( );

    /// <summary>
    /// 兼容旧单一会话读取：返回最早创建的会话
    /// </summary>
    internal InputSession? Session => sessions.Oldest;

    internal bool HasSession => sessions.Count > 0;

    internal int SessionCount => sessions.Count;

    /// <summary>
    /// 内容平移会改动手势基线，只在没有会话时执行
    /// </summary>
    internal bool CanRebase => sessions.Count == 0;

    /// <summary>
    /// 是否有输入序列在途：存在会话，或原生墨迹画布持有笔捕获
    /// </summary>
    public bool IsGestureActive => sessions.Count > 0 || InnerCanvas.IsStylusCaptured;

    internal bool IsSelectionSession => sessions.Has(BehaviorKind.SelectionTransform);

    internal bool IsPalmEraseSession => sessions.HasPalmErase( );

    /// <summary>
    /// 当前工具快照，工具差异判定的唯一读取入口
    /// </summary>
    internal ToolSnapshot Snapshot => new(DrawingAttributes.Mode, DrawingAttributes.ShapeKind, DrawingAttributes.Stamp, IsReadOnly);

    internal InputSession? ViewSession => sessions.FindByKind(BehaviorKind.ViewTransform);

    internal InputSession? SelectionSession => sessions.FindByKind(BehaviorKind.SelectionTransform);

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
        var (count, palmCount) = CountTouches(contacts);

        if (IsPalmTakeover(session, count, palmCount))
        {
            ApplyTarget(session, SessionPosition.Erase(SessionPhase.Active, EraseSource.Palm));
            return;
        }

        var d2 = GetMaxDistance2(contacts, count);
        var l2 = options.TouchSpacingThreshold2;
        var c2 = options.TouchDisplacementThreshold2;
        var x2 = Get1stFingerDispl2(contacts, touchStarts);
        var tool = Snapshot;
        var multiDrawFromDrawOnly = options.MultiDrawFromDrawOnly;
        var canEnterMultiDraw = tool.AllowsMultiDraw
            && (!multiDrawFromDrawOnly
                || (session.Position.Kind == BehaviorKind.Primary && session.Position.Phase == SessionPhase.Active));
        var palm = tool.EraseByPalm && count >= options.PalmEraseFingers;
        var (selectionAllInside, selectionMixed) = tool.IsSelectionEntry && count >= 2
            ? ClassifyTouchesAgainstSelection(contacts)
            : (false, false);
        var selectionAllOutside = !selectionAllInside && !selectionMixed;
        var target = session.Position.Kind switch
        {
            BehaviorKind.Primary => ReconcilePrimary(
                                session,
                                count,
                                d2,
                                l2,
                                c2,
                                x2,
                                palm,
                                canEnterMultiDraw,
                                multiDrawFromDrawOnly,
                                tool),
            BehaviorKind.Erase => ReconcileErase(
                                session,
                                count,
                                contacts.Count,
                                d2,
                                l2,
                                c2,
                                x2,
                                palm,
                                canEnterMultiDraw,
                                multiDrawFromDrawOnly,
                                tool),
            BehaviorKind.ViewTransform => ReconcileView(count),
            BehaviorKind.SelectionTransform => ReconcileSelection(
                                count,
                                d2,
                                l2,
                                selectionMixed,
                                selectionAllOutside,
                                palm,
                                canEnterMultiDraw,
                                IsPathGesture),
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

        if (target.Value.IsPalmErase
            && sessions.FindPalmErase( ) is { } existingPalm
            && !ReferenceEquals(existingPalm, session))
        {
            MergeIntoPalmErase(session, existingPalm);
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
        InnerCanvas.CommitStroke( );
        if (current.Primary is { CustomPipeline: true })
        {
            EndMultiTouch(current);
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
                    UpdateSession(current);
                }
                else if (ContinueMultiTouchStroke(current, e.TouchDevice.Id, e.GetTouchPoint(InnerCanvas).Position))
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
                UpdateViewTransform(current);
                break;

            case BehaviorKind.SelectionTransform:
                UpdateSelectionTouch( );
                break;
        }
    }
}
