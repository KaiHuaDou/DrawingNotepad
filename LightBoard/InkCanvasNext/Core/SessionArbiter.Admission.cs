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
            if (!TryFindNearbyActiveEraser(contact.Position, out var owner) || owner is null)
            {
                return StartTask(id, contact, canvasPos);
            }

            return AttachPointer(owner, id);
        }

        if (EraserCommitted)
        {
            return AdmitActiveEraser(id, contact);
        }

        if (Coordination == CoordinationMode.Independent)
        {
            if (sessions.Count == 1 && sessions.All[0] is { } existing && IsWithinCluster(existing, contact))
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
            if (!IsWithinCluster(collaborative, contact))
            {
                return default;
            }

            return AttachPointer(collaborative, id);
        }

        return StartTask(id, contact, canvasPos);
    }

    private bool IsStampStart(TouchContact contact)
    {
        return !contact.IsPalm && Snapshot.IsStamp && !HasArmedStampSession( ) && HasStampTarget( );
    }

    private bool HasArmedStampSession( )
    {
        foreach (var session in sessions.All)
        {
            if (session.Position.Kind == BehaviorKind.Primary && session.Primary is { StampArmed: true })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 橡皮已进入 Active：新触点并入邻近橡皮组的最近触点所在组，超过阈值新建独立橡皮组；
    /// 手掌只并入活动橡皮组，没有时才新建掌擦组
    /// </summary>
    private PointerAdmission AdmitActiveEraser(int id, TouchContact contact)
    {
        if (contact.IsPalm)
        {
            if (TryFindNearbyActiveEraser(contact.Position, out var palmOwner) && palmOwner is not null)
            {
                return AttachPointer(palmOwner, id);
            }

            return StartEraserSession(id, contact, SessionPosition.Erase(SessionPhase.Active, EraseSource.Palm));
        }

        if (TryFindNearestContact(contact.Position, out var owner) && owner is not null)
        {
            return AttachPointer(owner, id);
        }

        return StartEraserSession(id, contact, SessionPosition.Erase(SessionPhase.Active, EraseSource.Tool));
    }

    private bool TryFindNearbyActiveEraser(Point position, out InputSession? owner)
    {
        return TryFindNearestEraserContact(position, activeOnly: true, out owner);
    }

    private bool TryFindNearestContact(Point position, out InputSession? owner)
    {
        return TryFindNearestEraserContact(position, activeOnly: false, out owner);
    }

    private bool TryFindNearestEraserContact(Point position, bool activeOnly, out InputSession? owner)
    {
        var threshold = options.PalmMergeDistance2;
        var best = double.MaxValue;
        owner = null;

        foreach (var session in sessions.All)
        {
            if (session.Position.Kind != BehaviorKind.Erase)
            {
                continue;
            }

            if (activeOnly && session.Position.Phase != SessionPhase.Active)
            {
                continue;
            }

            foreach (var candidate in session.Contacts.Values)
            {
                var distance2 = Geometry.Distance2(candidate.Position, position);
                if (distance2 < best)
                {
                    best = distance2;
                    owner = session;
                }
            }
        }

        return owner is not null && best <= threshold;
    }

    private PointerAdmission StartEraserSession(int id, TouchContact contact, SessionPosition position)
    {
        var session = new InputSession( );
        session.AddPointer(id, contact);
        StartSession(session, position);
        CaptureAll(session);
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
