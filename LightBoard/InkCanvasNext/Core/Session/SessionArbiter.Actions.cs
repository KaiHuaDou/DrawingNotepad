using System.Linq;
using System.Windows;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private void ExitSlots(InputSession session, EdgeDef def, SessionPosition from, SessionPosition? to)
    {
        if (from.IsToolErase && to?.IsToolErase != true)
        {
            ReleaseStrokeEraser(session);
        }

        if (from.Kind == BehaviorKind.Primary && session.Primary is { CustomPipeline: true })
        {
            session.EndPrimaryPointers(InkHost.Strokes);
        }

        if (from.Kind == BehaviorKind.SelectionTransform)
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
        var fromCycle = from.IsPalmErase || from.IsAreaErase;
        var toCycle = to is not null && (to.Value.IsPalmErase || to.Value.IsAreaErase);
        if (fromCycle && !toCycle)
        {
            EndEraserCycle(session);
        }

        if (from.IsPalmErase)
        {
            session.ResetPalmEraseLifetime( );
        }

        if (to is null)
        {
            ReleaseAll(session);
        }

        if (from.Kind == BehaviorKind.Primary && (to is null || to.Value.Kind != BehaviorKind.Primary))
        {
            session.ClearPrimarySamples( );
        }

        if (from.Kind == BehaviorKind.Primary
            && session.Primary is { } leaving
            && (to is null || to.Value.Kind != BehaviorKind.Primary))
        {
            if (leaving.Shape is not null)
            {
                CancelShape(session);
            }

            var ids = session.SnapshotPointerIds( );
            if (from.Phase == SessionPhase.Pending && to is not null)
            {
                Laser.CancelActive(ids);
            }
            else
            {
                Laser.EndActive(ids);
            }

            session.ClearStampArmed( );
        }
    }

    private void EnterSlots(SessionPosition? from, SessionPosition to, EdgeId edge, InputSession session)
    {
        var primary = session.Primary;
        var tool = session.Tool;

        if (session.ReadOnly)
        {
            if (to.State == SessionState.View)
            {
                EnterViewSlot(from, session);
            }

            return;
        }

        if (from is null
            && to.State == SessionState.PrimaryPending
            && tool.IsStamp
            && primary is not null)
        {
            session.ArmStamp( );
        }

        if (to.IsPending && tool.WantsPreemptiveCapture)
        {
            session.CaptureAll(InkHost);
        }

        var activation = edge is EdgeId.PrimaryDrag or EdgeId.PrimaryMultiDraw
            or EdgeId.LineEraseDrag or EdgeId.AreaEraseDrag;
        if (activation && tool.WantsPreemptiveCapture)
        {
            session.CaptureAll(InkHost);
        }

        switch (to.State)
        {
            case SessionState.Selection:
                session.CaptureAll(InkHost);
                BeginSelectionTouch( );
                break;

            case SessionState.View:
                EnterViewSlot(from, session);
                break;

            case SessionState.ErasePalmActive:
                if (edge == EdgeId.MergeToPalm && session.Erase is { } mergedErase)
                {
                    mergedErase.AllowOverlap = true;
                }

                session.BeginPalmEraseLifetime( );
                ReleaseAll(session);
                session.CaptureAll(InkHost);
                break;

            case SessionState.PrimaryActive when primary is not null:
                if (edge is EdgeId.PrimaryMultiDraw or EdgeId.SelectionToMultiDraw)
                {
                    EnterCustomPrimaryPipeline(session, primary);
                }
                else if (activation && tool.IsInk && !primary.CustomPipeline)
                {
                    // 墨迹主操作进入自绘笔画输出；形状、图章与激光各有自己的输出
                    EnterCustomPrimaryPipeline(session, primary);
                }

                break;
        }
    }

    private void MergeSourceInto(InputSession target, InputSession source)
    {
        foreach (var (id, contact) in source.Contacts.ToArray( ))
        {
            sessions.DetachPointer(source, id);
            sessions.AttachPointer(target, id, contact);
        }

        MergeEraseBatch(target, source);
        if (source.Erase is { AreaEraseUsed: true } && target.Erase is { } targetErase)
        {
            targetErase.AreaEraseUsed = true;
        }

        ReleaseStrokeEraser(source);
        ReleaseSessionEraser(source);
    }

    private void EnterViewSlot(SessionPosition? from, InputSession session)
    {
        var view = session.View;
        if (from is null || from.Value.State != SessionState.View)
        {
            ReleaseAll(session);
            session.CaptureAll(InkHost);

            view?.PanDisplacement = default;

            // 手势开始补一屏余量，左/上已有空闲期补足的余量，这里只补右/下
            ApplyView(CurrentView, prefetchLeftTop: false);
        }

        if (view is not null)
        {
            InitGesture(session, view);
        }
    }

    private void JoinPrimaryPointer(
        InputSession session,
        PrimaryState primary,
        int touchId,
        Point canvasPoint,
        bool usesDevicePressure)
    {
        var tool = session.Tool;
        if (tool.IsShape || tool.IsStamp)
        {
            if (tool.IsStamp)
            {
                session.ClearStampArmed( );
            }

            return;
        }

        if (tool.IsLaser)
        {
            if (!Laser.HasCurrent(touchId))
            {
                Laser.Start(touchId, PenAttributes, canvasPoint);
            }

            primary.CustomPipeline = true;
            return;
        }

        if (!tool.AllowsMultiDraw)
        {
            return;
        }

        if (!primary.CustomPipeline)
        {
            EnterCustomPrimaryPipeline(session, primary);
        }
        else if (!session.TryGetPointer(touchId, out var pointer) || pointer.Primary?.Stroke is null)
        {
            StartPrimaryStroke(session, touchId, canvasPoint, usesDevicePressure);
        }
    }
}
