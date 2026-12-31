namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private readonly TransitionPlan plan = new( );

    /// <summary>
    /// 创建并进入一个新会话；会话须已带好初始指针且尚未加入管理器
    /// </summary>
    private void CreateSession(
        InputSession session,
        EdgeId edge,
        ToolSnapshot tool,
        SessionState? to = null,
        bool allowOverlap = false)
    {
        session.Tool = tool;
        var def = EdgeTable.Find(edge, SessionState.None, to);
        EnterSession(session, def, new SessionPosition(def.To), allowOverlap);
    }

    private void CommitPlan( )
    {
        for (var i = 0; i < plan.Steps.Count; i++)
        {
            var step = plan.Steps[i];
            if (step.Session.Position.State == SessionState.None || sessions.Contains(step.Session))
            {
                ApplyEdge(
                    step.Session,
                    EdgeTable.Find(step.Edge, step.Session.Position.State, step.To),
                    step.Target);
            }
        }

        plan.Clear( );
    }

    private void ApplyEdge(InputSession session, EdgeId edge, InputSession? mergeTarget = null)
    {
        var def = EdgeTable.Find(edge, session.Position.State);
        ApplyEdge(session, def, mergeTarget);
    }

    private void ApplyEdge(InputSession session, EdgeDef def, InputSession? mergeTarget = null)
    {
        var fromState = session.Position.State;
        var to = new SessionPosition(def.To);

        if (fromState == SessionState.None)
        {
            EnterSession(session, def, to);
            return;
        }

        var from = session.Position;
        if (from.State == def.To)
        {
            return;
        }

        if (def.To == SessionState.None)
        {
            ExitSession(session, def, from, mergeTarget);
            return;
        }

        TransitionSession(session, def, from, to);
    }

    private void EnterSession(InputSession session, EdgeDef def, SessionPosition to, bool allowOverlap = false)
    {
        session.Position = to;
        AllocateSlots(session, to, sameBehavior: false);
        if (allowOverlap && session.Erase is { } erase)
        {
            erase.AllowOverlap = true;
        }

        sessions.Add(session);
        EnterSlots(null, to, def.Id, session);
        if (def.Id == EdgeId.CreateSelection)
        {
            EnterCollaboration(session);
        }

        GroupSessionErasers(session);
    }

    private void ExitSession(InputSession session, EdgeDef def, SessionPosition from, InputSession? mergeTarget)
    {
        var lastSession = sessions.Count == 1;
        var hadOverride = session.OverridesEditing;

        if (mergeTarget is not null && def.Id == EdgeId.MergeSource)
        {
            MergeSourceInto(mergeTarget, session);
        }

        ExitSlots(session, def, from, null);
        ReleaseSessionResources(session);
        ReleaseCoordinationGroup(session);
        sessions.Remove(session);

        if (lastSession)
        {
            ApplyIdleMode(DrawingAttributes.Mode);

            // 手势期间不补余量也不刷新提示，全部会话结束时统一结算平移、补一屏余量并刷新一次
            ApplyView(CurrentView.Shifted(ApplyPendingRebase( )));
            UpdateEdgeHints( );
        }
        else if (hadOverride && !sessions.AnyOverridesEditing( ))
        {
            ApplyIdleMode(DrawingAttributes.Mode, cancelShapes: false);
        }
    }

    private void TransitionSession(InputSession session, EdgeDef def, SessionPosition from, SessionPosition to)
    {
        var wasOverride = session.OverridesEditing;

        if (to.State == SessionState.View)
        {
            EndOtherSessions(session);
        }

        ExitSlots(session, def, from, to);

        var sameBehavior = from.Kind == to.Kind;

        if (!sameBehavior)
        {
            session.ReleaseBehaviorState(from.Kind);
            if (from.Kind == BehaviorKind.Erase)
            {
                ReleaseSessionEraser(session);
            }
        }

        // 先写入新位置与新行为状态：EnterSlots 及其回调统一观察到迁移后的会话状态
        AllocateSlots(session, to, sameBehavior);
        session.Position = to;
        sessions.UpdatePosition(session, from, to);

        if (to.Kind == BehaviorKind.ViewTransform)
        {
            EnterCollaboration(session);
        }

        EnterSlots(from, to, def.Id, session);

        if (to.Kind == BehaviorKind.Erase
            && to.Phase == SessionPhase.Active
            && from.Kind != BehaviorKind.Erase)
        {
            GroupSessionErasers(session);
        }

        if (wasOverride && !session.OverridesEditing && !sessions.AnyOverridesEditing( ))
        {
            ApplyIdleMode(DrawingAttributes.Mode, cancelShapes: false);
        }
    }

    private static void AllocateSlots(InputSession session, SessionPosition to, bool sameBehavior)
    {
        session.Primary = to.Kind == BehaviorKind.Primary
            ? (sameBehavior ? session.Primary : null) ?? new PrimaryState( )
            : null;
        session.Erase = to.Kind == BehaviorKind.Erase
            ? (sameBehavior ? session.Erase : null) ?? new EraseState( )
            : null;
        session.View = to.Kind == BehaviorKind.ViewTransform
            ? (sameBehavior ? session.View : null) ?? new ViewTransformState( )
            : null;
    }

    /// <summary>
    /// 视口变换激活前结束其余会话，保证该会话独占输入
    /// </summary>
    private void EndOtherSessions(InputSession keep)
    {
        foreach (var other in sessions.Snapshot( ))
        {
            if (!ReferenceEquals(other, keep) && sessions.Contains(other))
            {
                ApplyEdge(other, EdgeId.ExclusiveExit);
            }
        }
    }

    private void ReleaseSessionResources(InputSession session)
    {
        if (session.Position.Kind == BehaviorKind.Erase)
        {
            ReleaseSessionEraser(session);
        }

        session.ClearBehaviorState( );
    }
}
