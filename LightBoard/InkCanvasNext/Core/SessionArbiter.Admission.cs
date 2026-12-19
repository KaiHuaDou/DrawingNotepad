using System.Windows;
using System.Windows.Input;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private readonly record struct PointerAdmission(InputSession? Session, bool JoinedPrimaryActive);

    /// <summary>
    /// 画布二态准入：独立态每指针新建任务；第二个触点与唯一既有会话并拢时切到协作态；
    /// 协作态只纳入与已纳入触点并拢的新触点，其余保持忽略
    /// </summary>
    private PointerAdmission AdmitPointer(int id, Point canvasPos)
    {
        if (!touches.TryGetValue(id, out var contact))
        {
            return default;
        }

        if (IsStampStart(contact))
        {
            if (!sessions.TryFindNearestEraserContact(
                    contact.Position,
                    options.PalmMergeDistance2,
                    activeOnly: true,
                    out var owner) || owner is null)
            {
                return StartTask(id, contact, canvasPos);
            }

            return AttachPointer(owner, id);
        }

        if (EraserCommitted)
        {
            return AdmitActiveEraser(id, contact);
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
                EnterCollaboration(existing);
                return AttachPointer(existing, id);
            }

            if (Snapshot.IsAreaErase && sessions.Count > 0)
            {
                EnterEraserCommit( );
                return AdmitActiveEraser(id, contact);
            }

            return StartTask(id, contact, canvasPos);
        }

        if (CoordinationGroup is { } collaborative)
        {
            if (!CanAdmitToSession(collaborative, contact))
            {
                return default;
            }

            return AttachPointer(collaborative, id);
        }

        return StartTask(id, contact, canvasPos);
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
    /// 橡皮已进入 Active：新触点并入邻近橡皮组的最近触点所在组，超过阈值新建独立橡皮组；
    /// 手掌只并入活动橡皮组，没有时才新建掌擦组
    /// </summary>
    private PointerAdmission AdmitActiveEraser(int id, TouchContact contact)
    {
        if (contact.IsPalm)
        {
            if (sessions.TryFindNearestEraserContact(
                    contact.Position,
                    options.PalmMergeDistance2,
                    activeOnly: true,
                    out var palmOwner) && palmOwner is not null)
            {
                return AttachPointer(palmOwner, id);
            }

            return StartEraserSession(id, contact, SessionPosition.Erase(SessionPhase.Active, EraseSource.Palm));
        }

        if (sessions.TryFindNearestEraserContact(
                contact.Position,
                options.PalmMergeDistance2,
                activeOnly: false,
                out var owner) && owner is not null)
        {
            return AttachPointer(owner, id);
        }

        return StartEraserSession(id, contact, SessionPosition.Erase(SessionPhase.Active, EraseSource.Tool));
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
        var handled = owner is null || Snapshot.HandlesEvent(owner) || isPalm;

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
            JoinPrimaryPointer(owner, activePrimary, id, canvasPos);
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

        return handled;
    }
}
