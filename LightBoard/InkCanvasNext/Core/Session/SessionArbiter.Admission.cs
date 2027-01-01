using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private readonly record struct PointerAdmission(InputSession? Session, bool JoinedPrimaryActive);

    /// <summary>
    /// 落指准入：按会话状态接受表判定加入、创建或丢弃
    /// </summary>
    private PointerAdmission AdmitPointer(int id, Point canvasPos)
    {
        if (!touches.TryGetValue(id, out var contact))
        {
            return default;
        }

        var tool = Snapshot;

        if (sessions.ViewOwner is { } viewOwner)
        {
            return AcceptsSession(viewOwner, contact)
                ? AttachPointer(viewOwner, id)
                : default;
        }

        if (IsReadOnly)
        {
            return AdmitReadOnly(id, contact, tool);
        }

        // 线擦与形状每根手指独立成会话
        if ((tool.IsEraseStroke || tool.IsShape) && !contact.IsPalm)
        {
            return StartTask(id, contact, canvasPos, tool);
        }

        if (TryAdmitSimultaneousLanding(id, contact, canvasPos, tool, out var landingAdmission))
        {
            return landingAdmission;
        }

        if (FindAreaEraserTarget(id, contact) is { } eraserOwner)
        {
            RecordAreaEraserJoin(id, eraserOwner, contact);
            return AttachPointer(eraserOwner, id);
        }

        if (IsIndependentFinger(contact, tool))
        {
            return StartTask(id, contact, canvasPos, tool);
        }

        if (IsStampStart(contact, tool))
        {
            return StartTask(id, contact, canvasPos, tool);
        }

        if (TryAdmitLandingGroup(id, contact, canvasPos, tool, out var groupAdmission))
        {
            return groupAdmission;
        }

        if (Coordination == CoordinationMode.Independent)
        {
            if (sessions.Count == 1
                && sessions.All[0] is { } existing
                && AcceptsSession(existing, contact))
            {
                if (ShouldStartSeparateTask(existing, contact))
                {
                    return StartTask(id, contact, canvasPos, tool);
                }

                EnterCollaboration(existing);
                return AttachPointer(existing, id);
            }

            return StartTask(id, contact, canvasPos, tool);
        }

        if (CoordinationGroup is { } collaborative)
        {
            if (ShouldStartSeparateTask(collaborative, contact))
            {
                return StartTask(id, contact, canvasPos, tool);
            }

            if (!AcceptsSession(collaborative, contact))
            {
                return IsAreaEraserSession(collaborative)
                    ? StartTask(id, contact, canvasPos, tool)
                    : default;
            }

            return AttachPointer(collaborative, id);
        }

        return StartTask(id, contact, canvasPos, tool);
    }

    /// <summary>
    /// 会话状态接受表：触点类型与度量按目标状态决定
    /// </summary>
    private bool AcceptsSession(InputSession session, TouchContact contact)
    {
        return session.Position.State switch
        {
            SessionState.View => session.IsWithinCluster(contact, options.TouchSpacingThreshold2),
            SessionState.AreaErasePending => contact.IsPalm
                ? session.IsWithinCluster(contact, options.TouchSpacingThreshold2)
                : IsNearSimultaneous(session, contact)
                    && session.IsWithinCluster(contact, options.TouchSpacingThreshold2),
            SessionState.PrimaryPending or SessionState.PrimaryActive => !contact.IsPalm || session.IsWithinCluster(contact, options.TouchSpacingThreshold2),
            SessionState.Selection => session.IsWithinCluster(contact, options.TouchSpacingThreshold2),
            _ => false,
        };
    }

    private PointerAdmission AdmitReadOnly(int id, TouchContact contact, ToolSnapshot tool)
    {
        if (sessions.Count == 1
            && sessions.All[0] is { } existing
            && AcceptsSession(existing, contact)
            && !ShouldStartSeparateTask(existing, contact))
        {
            EnterCollaboration(existing);
            return AttachPointer(existing, id);
        }

        if (Coordination == CoordinationMode.Collaborative
            && CoordinationGroup is { } group
            && AcceptsSession(group, contact)
            && !ShouldStartSeparateTask(group, contact))
        {
            return AttachPointer(group, id);
        }

        var session = new InputSession { ReadOnly = true };
        session.AddPointer(id, contact);
        CreateSession(session, EdgeId.CreatePrimary, tool);
        return new(session, false);
    }

    private bool IsIndependentFinger(TouchContact contact, ToolSnapshot tool)
    {
        return !options.ViewTransformEnabled && !contact.IsPalm && !tool.IsSelectionEntry;
    }

    /// <summary>
    /// 未起笔的主操作按逐个落指拆成独立会话，不并入已有候选会话
    /// </summary>
    private bool ShouldStartSeparateTask(InputSession session, TouchContact contact)
    {
        return !contact.IsPalm
            && session.Position.State == SessionState.PrimaryPending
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

    private bool IsStampStart(TouchContact contact, ToolSnapshot tool)
    {
        return !contact.IsPalm && tool.IsStamp && !sessions.HasArmedStampSession( ) && HasStampTarget(tool);
    }

    private PointerAdmission AttachPointer(InputSession session, int id)
    {
        var joinedPrimaryActive = session.Position.State == SessionState.PrimaryActive;
        AddPointerToSession(session, id);
        return new(session, joinedPrimaryActive);
    }

    private InputSession CreateTaskSession(
        int id,
        TouchContact contact,
        ToolSnapshot tool,
        EdgeId edge,
        SessionState? to = null,
        bool allowOverlap = false)
    {
        var session = new InputSession( );
        session.AddPointer(id, contact);
        CreateSession(session, edge, tool, to, allowOverlap);
        return session;
    }

    private EdgeId TaskEdge(ToolSnapshot tool, bool forcePendingErase, out SessionState? to)
    {
        to = null;
        if (tool.IsSelectionEntry)
        {
            return EdgeId.CreateSelection;
        }

        if (tool.IsEraseStroke)
        {
            return EdgeId.CreateLineErasePending;
        }

        if (tool.IsAreaErase)
        {
            if (!forcePendingErase && sessions.Count > 0)
            {
                to = SessionState.AreaEraseActive;
                return EdgeId.CreateAreaEraseActive;
            }

            return EdgeId.CreateAreaErasePending;
        }

        return EdgeId.CreatePrimary;
    }

    private PointerAdmission StartTask(int id, TouchContact contact, Point canvasPos, ToolSnapshot tool)
    {
        return StartTaskCore(id, contact, canvasPos, tool, forcePendingErase: false);
    }

    private PointerAdmission StartTaskCore(
        int id,
        TouchContact contact,
        Point canvasPos,
        ToolSnapshot tool,
        bool forcePendingErase)
    {
        if (contact.IsPalm)
        {
            // 选择工具下压在选区上的手掌不擦除
            if (tool.IsSelectionEntry && selection.HasSelection && selection.Bounds.Contains(canvasPos))
            {
                return default;
            }

            var palmSession = CreateTaskSession(id, contact, tool, EdgeId.CreatePalmErase);
            if (Coordination == CoordinationMode.Collaborative)
            {
                CoordinationGroup = palmSession;
            }

            return new(palmSession, false);
        }

        var edge = TaskEdge(tool, forcePendingErase, out var to);
        var session = CreateTaskSession(id, contact, tool, edge, to);
        if (Coordination == CoordinationMode.Collaborative && !tool.IsSelectionEntry)
        {
            CoordinationGroup = session;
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

        var canvasPos = e.GetTouchPoint(InkHost).Position;
        var tool = owner.Tool;

        if (owner.Position.Kind is BehaviorKind.SelectionTransform or BehaviorKind.ViewTransform)
        {
            e.TouchDevice.Capture(InkHost);
            return true;
        }

        if (owner.ReadOnly)
        {
            return handled;
        }

        if (joinedPrimaryActive
            && owner.Position.State == SessionState.PrimaryActive
            && owner.Primary is { } activePrimary)
        {
            e.TouchDevice.Capture(InkHost);

            if (tool.IsInk && !tool.IsStamp)
            {
                owner.AppendPrimarySamples(id, e, InkHost);
            }

            JoinPrimaryPointer(
                owner,
                activePrimary,
                id,
                canvasPos,
                TouchSamples.UsesDevicePressure(e.TouchDevice));
            return true;
        }

        if (owner.Position.State == SessionState.PrimaryPending
            && owner.Primary is { } pendingPrimary)
        {
            if (tool.IsShape && pendingPrimary.Shape is null)
            {
                StartShape(owner, pendingPrimary, id, canvasPos);
                e.TouchDevice.Capture(InkHost);
                return true;
            }

            if (tool.IsLaser)
            {
                Laser.Start(id, PenAttributes, canvasPos);
                e.TouchDevice.Capture(InkHost);
                return true;
            }
        }

        if (owner.Position.State == SessionState.PrimaryPending && tool.IsInk)
        {
            owner.AppendPrimarySamples(id, e, InkHost);
        }

        return handled;
    }
}
