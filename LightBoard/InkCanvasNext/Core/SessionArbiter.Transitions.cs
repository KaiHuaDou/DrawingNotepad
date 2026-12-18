using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    /// <summary>
    /// 创建并进入一个新会话；调用前 session 已带好初始指针/联系人且尚未加入管理器
    /// </summary>
    private void StartSession(InputSession session, SessionPosition target)
    {
        session.Position = target;
        session.Primary = target.Kind == BehaviorKind.Primary ? new PrimaryState( ) : null;
        session.Erase = target.Kind == BehaviorKind.Erase ? new EraseState( ) : null;
        session.View = target.Kind == BehaviorKind.ViewTransform ? new ViewTransformState( ) : null;

        sessions.Add(session);

        EnterSlots(
            null,
            target,
            false,
            session,
            session.Primary,
            session.Erase,
            session.View);
    }

    private void Transition(InputSession session, SessionPosition? to)
    {
        var from = session.Position;

        if (to is null)
        {
            var lastSession = sessions.Count == 1;
            var hadOverride = session.OverridesEditing;

            ExitSlots(session, null, multiEntry: false);
            ReleaseSessionResources(session);
            sessions.Remove(session);

            if (lastSession)
            {
                ApplyModeToEditing(DrawingAttributes.Mode);

                // 手势期间不补余量也不刷新提示，全部会话结束时统一结算平移、补一屏余量并刷新一次
                ApplyView(CurrentView.Shifted(ApplyPendingRebase( )));
                UpdateEdgeHints( );
            }
            else if (hadOverride && !AnySessionOverrides( ))
            {
                ApplyModeToEditing(DrawingAttributes.Mode, cancelShapes: false);
            }

            return;
        }

        var target = to.Value;
        if (from == target)
        {
            return;
        }

        Debug.Assert(target.Claim != ResourceClaim.None);

        var wasOverride = session.OverridesEditing;
        var multiEntry = IsPrimaryMultiEntry(session, target);

        ExitSlots(session, target, multiEntry);

        var sameBehavior = from.Kind == target.Kind;
        PrimaryState? primary = null;
        EraseState? erase = null;
        ViewTransformState? view = null;

        if (target.Kind == BehaviorKind.Primary)
        {
            primary = (sameBehavior ? session.Primary : null) ?? new PrimaryState( );
        }
        else if (target.Kind == BehaviorKind.Erase)
        {
            erase = (sameBehavior ? session.Erase : null) ?? new EraseState( );
        }
        else if (target.Kind == BehaviorKind.ViewTransform)
        {
            view = (sameBehavior ? session.View : null) ?? new ViewTransformState( );
        }

        if (!sameBehavior)
        {
            ReleaseBehaviorState(session, from.Kind);
        }

        // 先写入新位置与新行为状态：EnterSlots 及其回调统一观察到迁移后的会话状态
        session.Position = target;
        session.Primary = primary;
        session.Erase = erase;
        session.View = view;

        EnterSlots(
            from,
            target,
            multiEntry,
            session,
            primary,
            erase,
            view);

        if (wasOverride && !session.OverridesEditing && !AnySessionOverrides( ))
        {
            ApplyModeToEditing(DrawingAttributes.Mode, cancelShapes: false);
        }
    }

    /// <summary>
    /// 只能存在一个掌擦会话：已有掌擦会话时把当前会话的触点并入并结束当前会话
    /// </summary>
    private void MergeIntoPalmErase(InputSession source, InputSession target)
    {
        var ids = source.SnapshotPointerIds( );
        Transition(source, null);

        foreach (var id in ids)
        {
            if (!touches.TryGetValue(id, out var contact))
            {
                continue;
            }

            AddPointerToSession(target, id);
            contact.Device.Capture(InnerCanvas);
        }
    }

    private bool AnySessionOverrides( )
    {
        foreach (var session in sessions.All)
        {
            if (session.OverridesEditing)
            {
                return true;
            }
        }

        return false;
    }

    private void ReleaseBehaviorState(InputSession session, BehaviorKind oldKind)
    {
        switch (oldKind)
        {
            case BehaviorKind.Primary:
                session.Primary = null;
                break;
            case BehaviorKind.Erase:
                session.Erase = null;
                ReleaseSessionEraser(session);
                break;
            case BehaviorKind.ViewTransform:
                session.View = null;
                break;
        }
    }

    private void ReleaseSessionResources(InputSession session)
    {
        ReleaseBehaviorState(session, session.Position.Kind);
        session.Primary = null;
        session.Erase = null;
        session.View = null;
        ReleaseSessionEraser(session);
    }

    private static bool IsPrimaryMultiEntry(InputSession session, SessionPosition to)
    {
        if (to.Kind != BehaviorKind.Primary || to.Phase != SessionPhase.Active)
        {
            return false;
        }

        if (session.Position.Kind == BehaviorKind.Primary && session.Position.Phase == SessionPhase.Active)
        {
            return false;
        }

        if (session.Position.Kind == BehaviorKind.Primary && session.Position.Phase == SessionPhase.Pending)
        {
            return CountTouches(session.Contacts).Fingers > 1;
        }

        return true;
    }

    private void ExitSlots(
        InputSession from,
        SessionPosition? to,
        bool multiEntry)
    {
        if (from.Position.Kind == BehaviorKind.Primary && from.Primary is { CustomPipeline: true })
        {
            EndMultiTouch(from);
        }

        if (from.Position.Kind == BehaviorKind.SelectionTransform)
        {
            // 套索被手势接管时放弃路径，保留进入前的选区
            if (to is not null && IsPathGesture)
            {
                ResetSelectionGesture( );
                selectionVisual.ClearLasso( );
            }

            EndSelectionTouch( );
        }

        // 擦除周期先于编辑模式恢复结算：周期结束的回调可能换工具，恢复须按新工具执行
        var fromCycle = UsesEraserCycle(from);
        var toCycle = to is not null && UsesEraserCycle(to.Value);
        if (fromCycle && !toCycle)
        {
            EndEraserCycle(from);
        }

        if (from.Position.IsPalmErase && from.Position.Phase == SessionPhase.Active)
        {
            from.ResetPalmEraseLifetime( );
        }

        if (to is null)
        {
            ReleaseAll(from);
        }

        if (from.Position.Kind == BehaviorKind.Primary
            && from.Primary is { } leaving
            && (to is null || to.Value.Kind != BehaviorKind.Primary))
        {
            if (leaving.Shape is not null)
            {
                CancelShape(from);
            }

            var ids = from.SnapshotPointerIds( );
            if (from.Position.Phase == SessionPhase.Pending && to is not null)
            {
                Laser.CancelActive(ids);
            }
            else
            {
                Laser.EndActive(ids);
            }

            leaving.StampArmed = false;
        }
    }

    private void EnterSlots(
        SessionPosition? from,
        SessionPosition to,
        bool multiEntry,
        InputSession session,
        PrimaryState? primary,
        EraseState? erase,
        ViewTransformState? view)
    {
        if (from is null
            && to.Kind == BehaviorKind.Primary
            && to.Phase == SessionPhase.Pending
            && Snapshot.IsStamp
            && primary is not null)
        {
            primary.StampArmed = true;
        }

        if (to.Phase == SessionPhase.Pending
            && to.Kind is BehaviorKind.Primary or BehaviorKind.Erase
            && Snapshot.WantsPreemptiveCapture)
        {
            CaptureAll(session);
        }

        var fromPosition = from.GetValueOrDefault( );
        var activation = (from is not null
                && fromPosition.Kind == BehaviorKind.Primary && fromPosition.Phase == SessionPhase.Pending
                && to.Kind == BehaviorKind.Primary && to.Phase == SessionPhase.Active)
            || (from is not null
                && fromPosition.Kind == BehaviorKind.Erase && fromPosition.Phase == SessionPhase.Pending
                && fromPosition.Source == EraseSource.Tool
                && to.Kind == BehaviorKind.Erase && to.Phase == SessionPhase.Active && to.Source == EraseSource.Tool);
        if (activation && Snapshot.WantsPreemptiveCapture)
        {
            CaptureAll(session);
        }

        switch (to.Kind)
        {
            case BehaviorKind.SelectionTransform:
                InnerCanvas.ClearWet( );
                CaptureAll(session);
                BeginSelectionTouch( );
                break;

            case BehaviorKind.ViewTransform:
                if (from is null || fromPosition.Kind != BehaviorKind.ViewTransform)
                {
                    HandOffNativePrimarySessions(session);
                    ReleaseAll(session);
                    InnerCanvas.EditingMode = InkCanvasEditingMode.None;
                    InnerCanvas.ClearWet( );
                    CaptureAll(session);

                    view?.PanDisplacement = default;

                    // 手势开始补一屏余量，左/上已有空闲期补足的余量，这里只补右/下
                    ApplyView(CurrentView, prefetchLeftTop: false);
                }

                if (view is not null)
                {
                    InitGesture(session, view);
                }

                break;

            case BehaviorKind.Erase when to.Phase == SessionPhase.Active && to.Source == EraseSource.Palm:
                HandOffDrawingStroke(from, continues: false);
                HandOffNativePrimarySessions(session);
                session.BeginPalmEraseLifetime(erase!);
                ReleaseAll(session);
                InnerCanvas.EditingMode = InkCanvasEditingMode.None;
                InnerCanvas.ClearWet( );
                CaptureAll(session);
                break;

            case BehaviorKind.Primary when to.Phase == SessionPhase.Active && multiEntry && primary is not null:
                // 原绘制指在多指笔画里从触点续接，收笔处不渐细
                EnterCustomPrimaryPipeline(session, primary, from);
                break;

            case BehaviorKind.Primary when to.Phase == SessionPhase.Active && activation && primary is not null:
                // Pending 提交通常沿用原生笔画；若原生管线已被别的会话让位，则改由自绘输出承接
                if (InnerCanvas.EditingMode == InkCanvasEditingMode.None
                    && !Snapshot.IsReadOnly
                    && !Snapshot.IsErase
                    && !Snapshot.IsCustomTool
                    && !primary.CustomPipeline)
                {
                    EnterCustomPrimaryPipeline(session, primary, from);
                }

                break;
        }
    }

    /// <summary>
    /// 其他原生主操作会话仍在使用 InkCanvas 原生收笔时，先切到自绘多指输出，避免被新会话的 EditingMode=None 丢弃
    /// </summary>
    private void HandOffNativePrimarySessions(InputSession? excluding)
    {
        foreach (var other in sessions.Snapshot( ))
        {
            if (ReferenceEquals(other, excluding)
                || other.Position.Kind != BehaviorKind.Primary
                || other.Position.Phase != SessionPhase.Active
                || other.Primary is not { } primary
                || primary.CustomPipeline)
            {
                continue;
            }

            if (Snapshot.IsReadOnly || Snapshot.IsErase || Snapshot.IsCustomTool)
            {
                continue;
            }

            EnterCustomPrimaryPipeline(other, primary, other.Position);
        }
    }

    private void JoinPrimaryPointer(InputSession session, PrimaryState primary, int touchId, Point canvasPoint)
    {
        if (Snapshot.IsShape || Snapshot.IsStamp)
        {
            if (Snapshot.IsStamp)
            {
                primary.StampArmed = false;
            }

            return;
        }

        if (Snapshot.IsLaser)
        {
            if (!Laser.HasCurrent(touchId))
            {
                Laser.Start(touchId, InnerCanvas.DefaultDrawingAttributes, canvasPoint);
            }

            primary.CustomPipeline = true;
            return;
        }

        if (!Snapshot.AllowsMultiDraw)
        {
            return;
        }

        if (!primary.CustomPipeline)
        {
            EnterCustomPrimaryPipeline(session, primary, session.Position);
        }
        else if (!session.TryGetPointer(touchId, out var pointer) || pointer.Primary?.Stroke is null)
        {
            StartPrimaryStroke(session, touchId, canvasPoint);
        }
    }
}
