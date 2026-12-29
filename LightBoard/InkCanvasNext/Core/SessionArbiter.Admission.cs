using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private readonly record struct PointerAdmission(InputSession? Session, bool JoinedPrimaryActive);

    /// <summary>
    /// 画布二态准入：视口变换会话独占输入；Erase 会话阈值内并入最近会话；
    /// 独立态每指针新建任务；第二个触点与唯一既有会话并拢时切到协作态；
    /// 协作态只纳入与已纳入触点并拢的新触点，其余保持忽略
    /// </summary>
    private PointerAdmission AdmitPointer(int id, Point canvasPos)
    {
        if (!touches.TryGetValue(id, out var contact))
        {
            return default;
        }

        if (sessions.ViewOwner is { } viewOwner)
        {
            return CanAdmitToSession(viewOwner, contact)
                ? AttachPointer(viewOwner, id)
                : default;
        }

        if (sessions.TryFindNearestEraserContact(
                contact.Position,
                options.PalmMergeDistance2,
                out var eraserOwner)
            && eraserOwner is not null
            && (!IsIndependentFinger(contact) || eraserOwner.Position.IsPalmErase))
        {
            return AttachPointer(eraserOwner, id);
        }

        if (IsIndependentFinger(contact))
        {
            if (Snapshot.IsErase && sessions.Count > 0 && !EraserCommitted)
            {
                EnterEraserCommit( );
            }

            return StartTask(id, contact, canvasPos);
        }

        if (IsStampStart(contact))
        {
            return StartTask(id, contact, canvasPos);
        }

        if (EraserCommitted)
        {
            return AdmitActiveEraser(id, contact, canvasPos);
        }

        if (Snapshot.IsShape
            && !contact.IsPalm
            && sessions.Count > 0
            && sessions.All[0] is { Position: { Kind: BehaviorKind.Primary, Phase: SessionPhase.Active } })
        {
            return default;
        }

        if (Coordination == CoordinationMode.Independent)
        {
            if (sessions.Count == 1 && sessions.All[0] is { } existing
                && CanAdmitToSession(existing, contact))
            {
                if (ShouldStartSeparateTask(existing, contact))
                {
                    return StartTask(id, contact, canvasPos);
                }

                EnterCollaboration(existing);
                return AttachPointer(existing, id);
            }

            if (Snapshot.IsAreaErase && sessions.Count > 0)
            {
                EnterEraserCommit( );
                return AdmitActiveEraser(id, contact, canvasPos);
            }

            return StartTask(id, contact, canvasPos);
        }

        if (CoordinationGroup is { } collaborative)
        {
            if (ShouldStartSeparateTask(collaborative, contact))
            {
                return StartTask(id, contact, canvasPos);
            }

            if (!CanAdmitToSession(collaborative, contact))
            {
                return default;
            }

            return AttachPointer(collaborative, id);
        }

        return StartTask(id, contact, canvasPos);
    }

    /// <summary>
    /// 关闭视口变换时，非选择工具的手指各自建立独立任务
    /// </summary>
    private bool IsIndependentFinger(TouchContact contact)
    {
        return !options.ViewTransformEnabled && !contact.IsPalm && !Snapshot.IsSelectionEntry;
    }

    /// <summary>
    /// 未起笔的主操作按逐个落指拆成独立会话，不并入已有候选会话
    /// </summary>
    private bool ShouldStartSeparateTask(InputSession session, TouchContact contact)
    {
        return !contact.IsPalm
            && session.Position is { Kind: BehaviorKind.Primary, Phase: SessionPhase.Pending }
            && !IsNearSimultaneous(session, contact);
    }

    private bool IsNearSimultaneous(InputSession session, TouchContact candidate)
    {
        var window = options.SimultaneousTouchWindow;
        if (window <= 0)
        {
            return false;
        }

        var fingers = 0;
        var firstTick = candidate.DownTick;
        var lastTick = candidate.DownTick;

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

        return fingers > 0
            && Stopwatch.GetElapsedTime(firstTick, lastTick).TotalMilliseconds <= window;
    }

    /// <summary>
    /// 主操作会话按触点数量评估行为，手指落在同一会话；其他会话按近邻关系接纳触点
    /// </summary>
    private bool CanAdmitToSession(InputSession session, TouchContact contact)
    {
        if (contact.IsPalm)
        {
            return session.IsWithinCluster(contact, options.TouchSpacingThreshold2);
        }

        if (session.Position.Kind == BehaviorKind.Primary)
        {
            return true;
        }

        return session.IsWithinCluster(contact, options.TouchSpacingThreshold2);
    }

    private bool IsStampStart(TouchContact contact)
    {
        return !contact.IsPalm && Snapshot.IsStamp && !sessions.HasArmedStampSession( ) && HasStampTarget( );
    }

    /// <summary>
    /// 橡皮已进入 Active：阈值外的手指按当前工具另起普通会话，阈值外的手掌另起掌擦组；
    /// 阈值内的触点已在准入开始时并入最近的擦除组会话
    /// </summary>
    private PointerAdmission AdmitActiveEraser(int id, TouchContact contact, Point canvasPos)
    {
        if (contact.IsPalm)
        {
            return StartEraserSession(id, contact, SessionPosition.Erase(SessionPhase.Active, EraseSource.Palm));
        }

        return StartTask(id, contact, canvasPos);
    }

    private PointerAdmission StartEraserSession(int id, TouchContact contact, SessionPosition position)
    {
        var session = new InputSession( );
        session.AddPointer(id, contact);
        StartSession(session, position);
        session.CaptureAll(InnerCanvas);
        return new(session, false);
    }

    private PointerAdmission AttachPointer(InputSession session, int id)
    {
        var joinedPrimaryActive = session.Position.Kind == BehaviorKind.Primary
            && session.Position.Phase == SessionPhase.Active;
        AddPointerToSession(session, id);
        return new(session, joinedPrimaryActive);
    }

    private PointerAdmission StartTask(int id, TouchContact contact, Point canvasPos)
    {
        if (contact.IsPalm)
        {
            // 选择工具下压在选区上的手掌不擦除
            if (Snapshot.IsSelectionEntry && selection.HasSelection && selection.Bounds.Contains(canvasPos))
            {
                return default;
            }

            var palmSession = new InputSession( );
            palmSession.AddPointer(id, contact);
            StartSession(palmSession, SessionPosition.Erase(SessionPhase.Active, EraseSource.Palm));
            if (Coordination == CoordinationMode.Collaborative)
            {
                CoordinationGroup = palmSession;
            }

            return new(palmSession, false);
        }

        var tool = Snapshot;
        var session = new InputSession( );
        session.AddPointer(id, contact);

        if (tool.IsSelectionEntry)
        {
            StartSession(session, SessionPosition.SelectionActive);
            EnterCollaboration(session);
        }
        else if (tool.IsErase)
        {
            StartSession(session, SessionPosition.Erase(SessionPhase.Pending, EraseSource.Tool));
            if (Coordination == CoordinationMode.Collaborative)
            {
                CoordinationGroup = session;
            }
        }
        else
        {
            StartSession(session, SessionPosition.Primary(SessionPhase.Pending));
            if (Coordination == CoordinationMode.Collaborative)
            {
                CoordinationGroup = session;
            }
        }

        return new(session, false);
    }

    /// <summary>
    /// Down 事件在 UpdateSessions 之后的行为路由：捕获、待定形状/激光启动、Active 主操作指针加入
    /// </summary>
    private bool RoutePointerDown(
        InputSession? owner,
        int id,
        bool isPalm,
        TouchEventArgs e,
        bool joinedPrimaryActive)
    {
        var handled = owner is null || HandlesEvent(owner) || isPalm;

        if (owner is null || isPalm || !sessions.Contains(owner) || !owner.ContainsPointer(id))
        {
            return handled;
        }

        var canvasPos = e.GetTouchPoint(InnerCanvas).Position;

        if (owner.Position.Kind == BehaviorKind.SelectionTransform)
        {
            e.TouchDevice.Capture(InnerCanvas);
            return true;
        }

        if (owner.Position.Kind == BehaviorKind.ViewTransform)
        {
            e.TouchDevice.Capture(InnerCanvas);
            return true;
        }

        if (joinedPrimaryActive
            && owner.Position.Kind == BehaviorKind.Primary
            && owner.Position.Phase == SessionPhase.Active
            && owner.Primary is { } activePrimary)
        {
            e.TouchDevice.Capture(InnerCanvas);

            if (Snapshot.IsInk && !Snapshot.IsStamp)
            {
                owner.AppendPrimarySamples(id, e, InnerCanvas);
            }

            JoinPrimaryPointer(
                owner,
                activePrimary,
                id,
                canvasPos,
                TouchSamples.UsesDevicePressure(e.TouchDevice));
            return true;
        }

        if (owner.Position.Kind == BehaviorKind.Primary
            && owner.Position.Phase == SessionPhase.Pending
            && owner.Primary is { } pendingPrimary)
        {
            if (Snapshot.IsShape && pendingPrimary.Shape is null)
            {
                StartShape(pendingPrimary, id, canvasPos);
                e.TouchDevice.Capture(InnerCanvas);
                return true;
            }

            if (Snapshot.IsLaser)
            {
                Laser.Start(id, InnerCanvas.DefaultDrawingAttributes, canvasPos);
                e.TouchDevice.Capture(InnerCanvas);
                return true;
            }
        }

        if (owner.Position is { Kind: BehaviorKind.Primary, Phase: SessionPhase.Pending } && Snapshot.IsInk)
        {
            owner.AppendPrimarySamples(id, e, InnerCanvas);
        }

        return handled;
    }
}
