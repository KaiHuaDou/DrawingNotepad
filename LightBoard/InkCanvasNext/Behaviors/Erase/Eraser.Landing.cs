using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;

namespace InkCanvasNext;

// 同时落多指：邻近已有橡皮的手指不并入旧橡皮，改为新建可重叠的橡皮组
public partial class InkCanvasNext
{
    private bool TryAdmitSimultaneousLanding(
        int id,
        TouchContact contact,
        Point canvasPos,
        ToolSnapshot tool,
        out PointerAdmission admission)
    {
        admission = default;
        if (contact.IsPalm || options.SimultaneousTouchWindow <= 0)
        {
            return false;
        }

        List<int>? landingPeers = null;
        List<int>? joinedPeers = null;
        foreach (var (peerId, peer) in touches)
        {
            if (peerId == id || !IsSimultaneousLandingPair(peer, contact))
            {
                continue;
            }

            if (peer.InLandingBatch)
            {
                (landingPeers ??= []).Add(peerId);
            }
            else if (peer.JoinedAreaEraser)
            {
                (joinedPeers ??= []).Add(peerId);
            }
        }

        if (joinedPeers is not null && FindAreaEraserTarget(id, contact) is null)
        {
            joinedPeers = null;
        }

        if (landingPeers is null && joinedPeers is null)
        {
            return false;
        }

        if (!tool.IsAreaErase)
        {
            ConvertJoinedToTasks(joinedPeers, tool);
            MarkTouch(id, inBatch: true);
            admission = StartTask(id, contact, canvasPos, tool);
            return true;
        }

        var targets = new List<InputSession>( );
        if (landingPeers is not null)
        {
            foreach (var peerId in landingPeers)
            {
                if (sessions.Owner(peerId) is { } owner
                    && owner.Erase is { AllowOverlap: true }
                    && IsAreaEraserSession(owner)
                    && !targets.Contains(owner))
                {
                    targets.Add(owner);
                }
            }
        }

        if (joinedPeers is not null)
        {
            foreach (var peerId in joinedPeers)
            {
                MarkTouch(peerId, joined: false);
                if (DetachLandingPeer(peerId) is not { } peerContact)
                {
                    continue;
                }

                var peerTarget = FindLandingTarget(targets, peerContact);
                if (peerTarget is null)
                {
                    targets.Add(CreateLandingEraserSession(peerId, peerContact, tool));
                }
                else
                {
                    AttachLandingPointer(peerTarget, peerId, peerContact, tool);
                }
            }
        }

        var target = FindLandingTarget(targets, contact);
        if (target is null)
        {
            target = CreateLandingEraserSession(id, contact, tool);
        }
        else
        {
            AttachLandingPointer(target, id, contact, tool);
        }

        admission = new(target, false);
        return true;
    }

    private void ConvertJoinedToTasks(List<int>? joinedPeers, ToolSnapshot tool)
    {
        if (joinedPeers is null)
        {
            return;
        }

        foreach (var peerId in joinedPeers)
        {
            MarkTouch(peerId, joined: false);
            if (DetachLandingPeer(peerId) is not { } peerContact)
            {
                continue;
            }

            StartTaskCore(peerId, peerContact, default, tool, forcePendingErase: true);
            MarkTouch(peerId, inBatch: true);
        }
    }

    private bool IsSimultaneousLandingPair(TouchContact first, TouchContact second)
    {
        if (first.IsPalm || second.IsPalm)
        {
            return false;
        }

        var tolerance2 = options.SimultaneousTouchMoveTolerance2;
        if (first.MaxMove2 > tolerance2 || second.MaxMove2 > tolerance2)
        {
            return false;
        }

        var start = Math.Min(first.DownTick, second.DownTick);
        var end = Math.Max(first.DownTick, second.DownTick);
        return Stopwatch.GetElapsedTime(start, end).TotalMilliseconds <= options.SimultaneousTouchWindow;
    }

    private bool HasSimultaneousContact(InputSession session, TouchContact contact)
    {
        foreach (var existing in session.Contacts.Values)
        {
            if (IsSimultaneousLandingPair(existing, contact))
            {
                return true;
            }
        }

        return false;
    }

    private void RecordAreaEraserJoin(int id, InputSession session, TouchContact contact)
    {
        if (!contact.IsPalm && !HasSimultaneousContact(session, contact))
        {
            MarkTouch(id, joined: true);
        }
    }

    private TouchContact? DetachLandingPeer(int peerId)
    {
        if (!touches.TryGetValue(peerId, out var peerContact))
        {
            return null;
        }

        if (sessions.Owner(peerId) is not { } oldOwner)
        {
            return null;
        }

        sessions.DetachPointer(oldOwner, peerId);
        if (oldOwner.Contacts.Count == 0)
        {
            ApplyEdge(oldOwner, EdgeId.ContactExit);
        }

        return peerContact;
    }

    private InputSession? FindLandingTarget(List<InputSession> targets, TouchContact contact)
    {
        var candidate = ResolveCandidateCircle(contact);
        var threshold = Math.Max(options.EraserJoinDistance, candidate.Radius);
        InputSession? best = null;
        var bestDistance = double.MaxValue;
        foreach (var session in targets)
        {
            if (!IsAreaEraserSession(session) || session.Erase is not { AllowOverlap: true })
            {
                continue;
            }

            var circle = ResolveEraserCircle(session);
            if (!circle.Within(contact.Position, threshold))
            {
                continue;
            }

            var distance = circle.DistanceTo(contact.Position);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = session;
            }
        }

        return best;
    }

    private InputSession CreateLandingEraserSession(int id, TouchContact contact, ToolSnapshot tool)
    {
        var session = CreateTaskSession(id, contact, tool, EdgeId.CreateAreaEraseActive, allowOverlap: true);
        MarkTouch(id, joined: false, inBatch: true);
        session.CaptureAll(InkHost);
        PromoteLandingPalm(session);
        return session;
    }

    private void AttachLandingPointer(InputSession session, int id, TouchContact contact, ToolSnapshot tool)
    {
        sessions.AttachPointer(session, id, contact);
        MarkTouch(id, joined: false, inBatch: true);
        session.CaptureAll(InkHost);
        PromoteLandingPalm(session);
    }

    private void PromoteLandingPalm(InputSession session)
    {
        if (session.Contacts.CountTouches( ).Fingers < options.PalmEraseFingers)
        {
            return;
        }

        switch (session.Position.State)
        {
            case SessionState.AreaEraseActive:
                ApplyEdge(session, EdgeId.UpgradeToPalm);
                break;
            case SessionState.LineEraseActive:
                ApplyEdge(session, EdgeId.LineEraseToPalm);
                break;
        }
    }
}
