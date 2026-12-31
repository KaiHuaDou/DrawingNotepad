using System;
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
    public bool IsGestureActive => sessions.Count > 0 || InkHost.IsStylusCaptured;

    internal bool IsSelectionSession => sessions.SelectionOwner is not null;

    /// <summary>
    /// 当前工具快照，工具差异判定的唯一读取入口
    /// </summary>
    internal ToolSnapshot Snapshot => new(DrawingAttributes.Mode, DrawingAttributes.ShapeKind, DrawingAttributes.Stamp);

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
    /// 多会话迁移入口：对每个在册会话按自身触点集合求边并提交计划
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void UpdateSessions( )
    {
        var snapshot = sessions.Snapshot( );
        foreach (var session in snapshot)
        {
            if (sessions.Contains(session))
            {
                AppendSessionEdge(session);
            }
        }

        CommitPlan( );
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void UpdateSession(InputSession session)
    {
        AppendSessionEdge(session);
        CommitPlan( );
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void AppendSessionEdge(InputSession session)
    {
        if (session.Contacts.Count == 0)
        {
            plan.Add(session, EdgeId.ContactExit);
            return;
        }

        var contacts = session.Contacts;
        var (fingers, palms) = contacts.CountTouches( );
        var tool = session.Tool;
        var readOnly = session.ReadOnly;
        var allOutside = session.Position.Kind == BehaviorKind.SelectionTransform
            && selection.AllContactsOutside(contacts);
        var d2 = contacts.GetMaxDistance2(fingers);
        var l2 = options.TouchSpacingThreshold2;
        var c2 = options.TouchDisplacementThreshold2;
        var x2 = contacts.GetMaxFingerDispl2(touchStarts);
        var simultaneous = contacts.IsNearSimultaneous(options.SimultaneousTouchWindow, options.SimultaneousTouchMoveTolerance2);
        var downTogether = tool.IsStamp && contacts.DownTogether(options.SimultaneousTouchWindow);
        var movedBeyondTap = tool.IsStamp && x2 > options.SimultaneousTouchMoveTolerance2;
        var multiDrawFromDrawOnly = options.MultiDrawFromDrawOnly;
        var viewTransformEnabled = options.ViewTransformEnabled;
        var canEnterMultiDraw = tool.AllowsMultiDraw
            && (!multiDrawFromDrawOnly || session.Position.State == SessionState.PrimaryActive);
        var palm = !readOnly && fingers >= options.PalmEraseFingers;
        var (selectionAllInside, selectionMixed) = !readOnly && tool.IsSelectionEntry && fingers >= 2
            ? selection.ClassifyTouches(contacts)
            : (false, false);
        var selectionAllOutside = !selectionAllInside && !selectionMixed;
        if (!readOnly && tool.IsStamp && session.Position.State == SessionState.PrimaryPending
            && fingers >= 2 && movedBeyondTap)
        {
            session.ClearStampArmed( );
        }

        var facts = new SessionEvent(
            contacts.Count,
            fingers,
            palms,
            d2,
            l2,
            c2,
            x2,
            simultaneous,
            palm,
            canEnterMultiDraw,
            multiDrawFromDrawOnly,
            viewTransformEnabled,
            tool.IsErase,
            tool.AllowsMultiDraw,
            tool.IsStamp,
            !readOnly,
            selectionMixed,
            selectionAllOutside,
            allOutside,
            IsPathGesture,
            readOnly,
            downTogether,
            movedBeyondTap);
        if (SessionRules.ResolveTick(session.Position.State, facts) is { } edge)
        {
            plan.Add(session, edge);
        }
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
            current.EndPrimaryPointers(InkHost.Strokes);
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
                UpdateLaserIfActive(current, e);
                if (current.Position.Phase == SessionPhase.Pending)
                {
                    if (current.Tool.IsInk)
                    {
                        current.AppendPrimarySamples(e.TouchDevice.Id, e, InkHost);
                    }

                    UpdateSession(current);
                }
                else if (current.ContinueStroke(e.TouchDevice.Id, e, InkHost))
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
