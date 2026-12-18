using System.Windows;
using System.Windows.Input;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private readonly record struct PointerAdmission(InputSession? Session, bool JoinedPrimaryActive);

    /// <summary>
    /// 多会话准入：按指针角色/资源归属决定加入哪个会话，或开启新会话
    /// </summary>
    private PointerAdmission AdmitPointer(int id, bool isPalm, Point canvasPos)
    {
        if (!touches.TryGetValue(id, out var contact))
        {
            return default;
        }

        return isPalm ? AdmitPalm(id, contact, canvasPos) : AdmitFinger(id, contact);
    }

    private PointerAdmission AdmitPalm(int id, TouchContact contact, Point canvasPos)
    {
        // 选区内落掌：不启动擦除，作为触点附属于选区会话
        if (sessions.FindByKind(BehaviorKind.SelectionTransform) is { } selectionSession
            && selection.HasSelection
            && selection.Bounds.Contains(canvasPos))
        {
            AddPointerToSession(selectionSession, id);
            return new(selectionSession, false);
        }

        // 已有掌擦/擦除会话：同一擦除会话追加手掌，保持单橡皮聚类语义
        if (sessions.FindPalmErase( ) is { } palmSession)
        {
            AddPointerToSession(palmSession, id);
            return new(palmSession, false);
        }

        if (sessions.FindByKind(BehaviorKind.Erase) is { } eraseSession)
        {
            AddPointerToSession(eraseSession, id);
            return new(eraseSession, false);
        }

        // 碎片聚类把既有会话指针转成了手掌：并入该会话，由会话迁移转为掌擦
        if (sessions.FindPalmOnlySession( ) is { } fragmentSession)
        {
            AddPointerToSession(fragmentSession, id);
            return new(fragmentSession, false);
        }

        // 其余情况（主操作/视口/选区在途）：开启独立掌擦会话，允许与绘制并存
        var session = new InputSession( );
        session.AddPointer(id, contact);
        StartSession(session, SessionPosition.Erase(SessionPhase.Active, EraseSource.Palm));
        return new(session, false);
    }

    private PointerAdmission AdmitFinger(int id, TouchContact contact)
    {
        if (sessions.FindByKind(BehaviorKind.ViewTransform) is { } viewSession)
        {
            AddPointerToSession(viewSession, id);
            return new(viewSession, false);
        }

        if (sessions.FindByKind(BehaviorKind.SelectionTransform) is { } selectionSession)
        {
            AddPointerToSession(selectionSession, id);
            return new(selectionSession, false);
        }

        if (sessions.FindByKind(BehaviorKind.Primary) is { } primarySession)
        {
            var wasActive = primarySession.Position.Kind == BehaviorKind.Primary
                && primarySession.Position.Phase == SessionPhase.Active;
            AddPointerToSession(primarySession, id);
            return new(primarySession, wasActive);
        }

        // 既有擦除会话（含掌擦）吸收后续手指：保持单擦除会话与剩余手指续擦语义；
        // 主操作先起、手掌后落的情况由 AdmitPalm 另开掌擦会话实现并存
        if (sessions.FindByKind(BehaviorKind.Erase) is { } eraseSession)
        {
            AddPointerToSession(eraseSession, id);
            return new(eraseSession, false);
        }

        var tool = Snapshot;
        var session = new InputSession( );
        if (tool.IsSelectionEntry)
        {
            session.AddPointer(id, contact);
            StartSession(session, SessionPosition.SelectionActive);
        }
        else if (tool.IsErase)
        {
            session.AddPointer(id, contact);
            StartSession(session, SessionPosition.Erase(SessionPhase.Pending, EraseSource.Tool));
        }
        else
        {
            session.AddPointer(id, contact);
            StartSession(session, SessionPosition.Primary(SessionPhase.Pending));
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
        var handled = (owner is not null && HandlesEvent(owner)) || isPalm;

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
