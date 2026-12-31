using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;

namespace InkCanvasNext;

// 同时落多指：邻近已有橡皮的手指不并入旧橡皮，改为新建可重叠的橡皮组
public partial class InkCanvasNext
{
    private readonly HashSet<int> eraserJoinedLandings = [];
    private readonly HashSet<int> simultaneousLandings = [];

    private bool TryAdmitSimultaneousLanding(
        int id,
        TouchContact contact,
        Point canvasPos,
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

            if (simultaneousLandings.Contains(peerId))
            {
                (landingPeers ??= []).Add(peerId);
            }
            else if (eraserJoinedLandings.Contains(peerId))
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

        if (!Snapshot.IsAreaErase)
        {
            ConvertJoinedToTasks(joinedPeers);
            simultaneousLandings.Add(id);
            admission = StartTask(id, contact, canvasPos);
            return true;
        }

        var targets = new List<InputSession>( );
        if (landingPeers is not null)
        {
            foreach (var peerId in landingPeers)
            {
                if (sessions.Owner(peerId) is { AllowEraserOverlap: true } owner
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
                eraserJoinedLandings.Remove(peerId);
                if (DetachLandingPeer(peerId) is not { } peerContact)
                {
                    continue;
                }

                var peerTarget = FindLandingTarget(targets, peerId, peerContact);
                if (peerTarget is null)
                {
                    var created = CreateLandingEraserSession(peerId, peerContact);
                    targets.Add(created);
                }
                else
                {
                    AttachLandingPointer(peerTarget, peerId, peerContact);
                }
            }
        }

        var target = FindLandingTarget(targets, id, contact);
        if (target is null)
        {
            target = CreateLandingEraserSession(id, contact);
        }
        else
        {
            AttachLandingPointer(target, id, contact);
        }

        admission = new(target, false);
        return true;
    }

    private void ConvertJoinedToTasks(List<int>? joinedPeers)
    {
        if (joinedPeers is null)
        {
            return;
        }

        foreach (var peerId in joinedPeers)
        {
            eraserJoinedLandings.Remove(peerId);
            if (DetachLandingPeer(peerId) is not { } peerContact)
            {
                continue;
            }

            StartLandingTaskSession(peerId, peerContact);
            simultaneousLandings.Add(peerId);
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
            eraserJoinedLandings.Add(id);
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
            Transition(oldOwner, null);
        }

        return peerContact;
    }

    private InputSession? FindLandingTarget(List<InputSession> targets, int id, TouchContact contact)
    {
        var candidate = ResolveCandidateCircle(id, contact);
        var threshold = Math.Max(options.EraserJoinDistance, candidate.Radius);
        InputSession? best = null;
        var bestDistance = double.MaxValue;
        foreach (var session in targets)
        {
            if (!IsAreaEraserSession(session) || !session.AllowEraserOverlap)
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

    private InputSession CreateLandingEraserSession(int id, TouchContact contact)
    {
        var session = new InputSession { AllowEraserOverlap = true };
        session.AddPointer(id, contact);
        eraserJoinedLandings.Remove(id);
        simultaneousLandings.Add(id);
        StartSession(session, SessionPosition.Erase(SessionPhase.Active, EraseSource.Tool));
        session.CaptureAll(InkHost);
        PromoteLandingPalm(session);
        return session;
    }

    private void AttachLandingPointer(InputSession session, int id, TouchContact contact)
    {
        sessions.AttachPointer(session, id, contact);
        eraserJoinedLandings.Remove(id);
        simultaneousLandings.Add(id);
        session.CaptureAll(InkHost);
        PromoteLandingPalm(session);
    }

    private void PromoteLandingPalm(InputSession session)
    {
        if (!session.Position.IsToolErase
            || session.Contacts.CountTouches( ).Fingers < options.PalmEraseFingers)
        {
            return;
        }

        ApplyTarget(session, SessionPosition.Erase(SessionPhase.Active, EraseSource.Palm));
    }

    private void StartLandingTaskSession(int id, TouchContact contact)
    {
        var session = new InputSession( );
        session.AddPointer(id, contact);
        if (Snapshot.IsSelectionEntry)
        {
            StartSession(session, SessionPosition.SelectionActive);
            EnterCollaboration(session);
        }
        else if (Snapshot.IsErase)
        {
            StartSession(session, SessionPosition.Erase(SessionPhase.Pending, EraseSource.Tool));
        }
        else
        {
            StartSession(session, SessionPosition.Primary(SessionPhase.Pending));
        }
    }

    private void ForgetLandingContact(int id)
    {
        eraserJoinedLandings.Remove(id);
        simultaneousLandings.Remove(id);
    }

    private void ResetLandingState( )
    {
        eraserJoinedLandings.Clear( );
        simultaneousLandings.Clear( );
    }
}
