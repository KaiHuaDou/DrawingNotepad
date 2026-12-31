using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace InkCanvasNext;

// 面积擦分组：多触点拆分、掌擦组形成与会话归并
public partial class InkCanvasNext
{
    private static bool IsPalmGroupCandidate(InputSession session)
    {
        if (session.Contacts.Count == 0 || session.AllowEraserOverlap)
        {
            return false;
        }

        if (session.Position.Kind == BehaviorKind.Primary && session.Position.Phase == SessionPhase.Pending)
        {
            return true;
        }

        return session.Position.IsToolErase
            && session.Erase is not { ToolMismatch: true };
    }

    private void FormPalmEraseGroups( )
    {
        var fingerTarget = options.PalmEraseFingers;
        if (options.SimultaneousTouchWindow <= 0 || fingerTarget <= 0)
        {
            return;
        }

        var candidates = new List<InputSession>( );
        foreach (var session in sessions.All)
        {
            if (IsPalmGroupCandidate(session) && CanJoinPalmBatch(session))
            {
                candidates.Add(session);
            }
        }

        if (candidates.Count == 0)
        {
            return;
        }

        var clusters = BuildSessionClusters(candidates);
        var remaining = new List<InputSession>( );
        foreach (var cluster in clusters)
        {
            if (FingerCount(cluster) >= fingerTarget && AreSessionsNearSimultaneous(cluster))
            {
                MergeToPalmSession(cluster);
                continue;
            }

            remaining.AddRange(cluster);
        }

        if (remaining.Count == 0 || !Snapshot.IsErase || FingerCount(remaining) < fingerTarget
            || !AreSessionsNearSimultaneous(remaining))
        {
            return;
        }

        MergeToPalmSession(remaining);
    }

    private bool CanJoinPalmBatch(InputSession session)
    {
        foreach (var contact in session.Contacts.Values)
        {
            if (contact.IsPalm || contact.MaxMove2 > options.SimultaneousTouchMoveTolerance2)
            {
                return false;
            }
        }

        return true;
    }

    private static int FingerCount(IReadOnlyList<InputSession> sessions)
    {
        var count = 0;
        foreach (var session in sessions)
        {
            count += session.Contacts.Count;
        }

        return count;
    }

    private bool AreSessionsNearSimultaneous(IReadOnlyList<InputSession> cluster)
    {
        var window = options.SimultaneousTouchWindow;
        var firstTick = long.MaxValue;
        var lastTick = long.MinValue;
        var fingers = 0;

        foreach (var session in cluster)
        {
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
        }

        return fingers > 0
            && Stopwatch.GetElapsedTime(firstTick, lastTick).TotalMilliseconds <= window;
    }

    private List<List<InputSession>> BuildSessionClusters(List<InputSession> candidates)
    {
        var limit2 = options.TouchSpacingThreshold2;
        var visited = new bool[candidates.Count];
        var clusters = new List<List<InputSession>>( );

        for (var i = 0; i < candidates.Count; i++)
        {
            if (visited[i])
            {
                continue;
            }

            var cluster = new List<InputSession>( );
            var queue = new Queue<int>( );
            visited[i] = true;
            queue.Enqueue(i);

            while (queue.Count > 0)
            {
                var index = queue.Dequeue( );
                var session = candidates[index];
                cluster.Add(session);

                for (var j = 0; j < candidates.Count; j++)
                {
                    if (visited[j] || !SessionsWithinSpacing(session, candidates[j], limit2))
                    {
                        continue;
                    }

                    visited[j] = true;
                    queue.Enqueue(j);
                }
            }

            clusters.Add(cluster);
        }

        return clusters;
    }

    private static bool SessionsWithinSpacing(InputSession a, InputSession b, double limit2)
    {
        foreach (var first in a.Contacts.Values)
        {
            foreach (var second in b.Contacts.Values)
            {
                if (Geometry2D.Distance2(first.Position, second.Position) <= limit2)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void MergeToPalmSession(List<InputSession> cluster)
    {
        var target = cluster[0];
        foreach (var session in cluster)
        {
            if (sessions.IndexOf(session) < sessions.IndexOf(target))
            {
                target = session;
            }
        }

        foreach (var other in cluster)
        {
            if (!ReferenceEquals(other, target) && sessions.Contains(other))
            {
                MergeAreaEraserSessions(target, other);
            }
        }

        target.AllowEraserOverlap = true;
        ApplyTarget(target, SessionPosition.Erase(SessionPhase.Active, EraseSource.Palm));
    }

    private void MergeAreaEraserSessions(InputSession target, InputSession other)
    {
        foreach (var (id, contact) in other.Contacts.ToArray( ))
        {
            sessions.DetachPointer(other, id);
            sessions.AttachPointer(target, id, contact);
        }

        MergeEraseBatch(target, other);
        if (other.Erase is { AreaEraseUsed: true } && target.Erase is { } targetErase)
        {
            targetErase.AreaEraseUsed = true;
        }

        ReleaseStrokeEraser(other);
        ReleaseSessionEraser(other);
        Transition(other, null);

        if (target.Position.Kind == BehaviorKind.Erase && target.Erase is not null)
        {
            var source = target.Position.IsPalmErase || HasPalmContact(target)
                ? EraseSource.Palm
                : target.Position.Source ?? EraseSource.Tool;
            ApplyTarget(target, SessionPosition.Erase(SessionPhase.Active, source));
        }
    }

    private static bool HasPalmContact(InputSession session)
    {
        foreach (var contact in session.Contacts.Values)
        {
            if (contact.IsPalm)
            {
                return true;
            }
        }

        return false;
    }

    // 进入 Erase 时的多触点分组：按落下顺序逐个并入已有组或新建组
    private void GroupSessionErasers(InputSession session)
    {
        if (session.Position.Kind != BehaviorKind.Erase
            || session.Position.Phase != SessionPhase.Active
            || session.Contacts.Count <= 1)
        {
            return;
        }

        var groups = new List<(List<int> Ids, OrderedDictionary<int, TouchContact> Contacts)>( );
        foreach (var (id, contact) in session.Contacts)
        {
            var candidate = ResolveCandidateCircle(id, contact);
            var threshold = Math.Max(options.EraserJoinDistance, candidate.Radius);
            var best = -1;
            var bestDistance = double.MaxValue;
            for (var i = 0; i < groups.Count; i++)
            {
                var circle = ResolveEraserCircle(groups[i].Contacts, null);
                if (!circle.Within(contact.Position, threshold))
                {
                    continue;
                }

                var distance = circle.DistanceTo(contact.Position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }

            if (best < 0)
            {
                var contacts = new OrderedDictionary<int, TouchContact>
                {
                    [id] = contact
                };
                groups.Add(([id], contacts));
            }
            else
            {
                groups[best].Ids.Add(id);
                groups[best].Contacts[id] = contact;
            }
        }

        if (groups.Count <= 1)
        {
            return;
        }

        var source = session.Position.Source ?? EraseSource.Tool;
        for (var i = 1; i < groups.Count; i++)
        {
            var newSession = new InputSession( );
            foreach (var id in groups[i].Ids)
            {
                var contact = groups[i].Contacts[id];
                sessions.DetachPointer(session, id);
                newSession.AddPointer(id, contact);
            }

            if (newSession.Contacts.Count > 0)
            {
                StartSession(newSession, SessionPosition.Erase(SessionPhase.Active, source));
            }
        }
    }
}
