using System.Collections.Generic;
using System.Windows;

namespace InkCanvasNext;

/// <summary>
/// 会话组容器：按创建顺序保存触点组，维护指针归属索引与独占资源槽
/// </summary>
internal sealed class SessionManager
{
    private readonly List<InputSession> sessions = [];

    private readonly Dictionary<int, InputSession> owners = [];

    internal InputSession? ViewOwner { get; private set; }

    internal InputSession? SelectionOwner { get; private set; }

    internal int Count => sessions.Count;

    internal IReadOnlyList<InputSession> All => sessions;

    internal void Add(InputSession session)
    {
        if (!sessions.Contains(session))
        {
            sessions.Add(session);
        }

        foreach (var id in session.Pointers.Keys)
        {
            owners[id] = session;
        }

        AcquireClaim(session, session.Position);
    }

    internal void Remove(InputSession session)
    {
        ReleaseClaim(session);
        sessions.Remove(session);

        foreach (var id in session.Pointers.Keys)
        {
            if (owners.TryGetValue(id, out var owner) && ReferenceEquals(owner, session))
            {
                owners.Remove(id);
            }
        }
    }

    /// <summary>
    /// 行为迁移后同步独占资源槽；共享写不需要槽位
    /// </summary>
    internal void UpdatePosition(InputSession session, SessionPosition previous, SessionPosition current)
    {
        if (previous.Claim == current.Claim)
        {
            return;
        }

        ReleaseClaim(session, previous.Claim);
        AcquireClaim(session, current);
    }

    /// <summary>
    /// 把物理触点加入会话并同步归属索引；调用方不得再单独修改 Session.Pointers
    /// </summary>
    internal void AttachPointer(InputSession session, int pointerId, TouchContact contact)
    {
        session.AddPointer(pointerId, contact);
        owners[pointerId] = session;
    }

    /// <summary>
    /// 从会话移除物理触点并解除归属索引
    /// </summary>
    internal bool DetachPointer(InputSession session, int pointerId)
    {
        if (owners.TryGetValue(pointerId, out var owner) && ReferenceEquals(owner, session))
        {
            owners.Remove(pointerId);
        }

        return session.RemovePointer(pointerId);
    }

    internal InputSession? Owner(int pointerId)
    {
        return owners.TryGetValue(pointerId, out var session) ? session : null;
    }

    internal bool HasExclusiveConflict(InputSession requesting, SessionPosition target)
    {
        return target.Claim switch
        {
            ResourceClaim.View => ViewOwner is not null && !ReferenceEquals(ViewOwner, requesting),
            ResourceClaim.Selection => SelectionOwner is not null && !ReferenceEquals(SelectionOwner, requesting),
            _ => false
        };
    }

    internal bool Contains(InputSession session)
    {
        return sessions.Contains(session);
    }

    internal int IndexOf(InputSession? session)
    {
        if (session is null)
        {
            return -1;
        }

        for (var i = 0; i < sessions.Count; i++)
        {
            if (ReferenceEquals(sessions[i], session))
            {
                return i;
            }
        }

        return -1;
    }

    internal bool AnyOverridesEditing( )
    {
        foreach (var session in sessions)
        {
            if (session.OverridesEditing)
            {
                return true;
            }
        }

        return false;
    }

    internal bool HasArmedStampSession( )
    {
        foreach (var session in sessions)
        {
            if (session.Position.Kind == BehaviorKind.Primary && session.Primary is { StampArmed: true })
            {
                return true;
            }
        }

        return false;
    }

    internal bool TryFindNearestEraserContact(
        Point position,
        double maxDistance2,
        bool activeOnly,
        out InputSession? owner)
    {
        var best = double.MaxValue;
        owner = null;

        foreach (var session in sessions)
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

        return owner is not null && best <= maxDistance2;
    }

    internal InputSession[] Snapshot( )
    {
        return [.. sessions];
    }

    internal void Clear( )
    {
        sessions.Clear( );
        owners.Clear( );
        ViewOwner = null;
        SelectionOwner = null;
    }

    private void AcquireClaim(InputSession session, SessionPosition position)
    {
        switch (position.Claim)
        {
            case ResourceClaim.View:
                ViewOwner = session;
                break;
            case ResourceClaim.Selection:
                SelectionOwner = session;
                break;
        }
    }

    private void ReleaseClaim(InputSession session)
    {
        ReleaseClaim(session, session.Position.Claim);
    }

    private void ReleaseClaim(InputSession session, ResourceClaim claim)
    {
        switch (claim)
        {
            case ResourceClaim.View when ReferenceEquals(ViewOwner, session):
                ViewOwner = null;
                break;
            case ResourceClaim.Selection when ReferenceEquals(SelectionOwner, session):
                SelectionOwner = null;
                break;
        }
    }
}
