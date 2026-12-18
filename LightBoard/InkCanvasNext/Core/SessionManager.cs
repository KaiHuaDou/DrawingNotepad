using System.Collections.Generic;

namespace InkCanvasNext;

/// <summary>
/// 多会话与指针归属管理：按创建顺序保存会话，按指针 id 查所属会话；
/// 资源规则集中在这里：View / Selection 独占，Primary / Erase 共享 InkWrite 可并存
/// </summary>
internal sealed class SessionManager
{
    private readonly List<InputSession> sessions = [];

    private readonly Dictionary<int, InputSession> owners = [];

    internal int Count => sessions.Count;

    internal IReadOnlyList<InputSession> All => sessions;

    /// <summary>
    /// 最早创建的会话；仅用于旧单一会话读取与调试展示
    /// </summary>
    internal InputSession? Oldest => sessions.Count > 0 ? sessions[0] : null;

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
    }

    internal void Remove(InputSession session)
    {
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

    internal InputSession? FindOwner(int pointerId)
    {
        return owners.TryGetValue(pointerId, out var session) ? session : null;
    }

    internal InputSession? FindByKind(BehaviorKind kind)
    {
        foreach (var session in sessions)
        {
            if (session.Position.Kind == kind)
            {
                return session;
            }
        }

        return null;
    }

    internal InputSession? FindPalmErase( )
    {
        foreach (var session in sessions)
        {
            if (session.Position.IsPalmErase)
            {
                return session;
            }
        }

        return null;
    }

    internal bool Has(BehaviorKind kind)
    {
        return FindByKind(kind) is not null;
    }

    internal bool HasPalmErase( )
    {
        return FindPalmErase( ) is not null;
    }

    /// <summary>
    /// 找出仅包含手掌触点的会话：碎片聚类把既有会话手指转成手掌后用于并入
    /// </summary>
    internal InputSession? FindPalmOnlySession( )
    {
        foreach (var candidate in sessions)
        {
            var hasPalm = false;
            var hasFinger = false;

            foreach (var contact in candidate.Contacts.Values)
            {
                if (contact.IsPalm)
                {
                    hasPalm = true;
                }
                else
                {
                    hasFinger = true;
                    break;
                }
            }

            if (hasPalm && !hasFinger)
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>
    /// 独占资源冲突：同一时刻只允许一个同 Claim 的排除型会话；InkWrite 可并存
    /// </summary>
    internal bool HasExclusiveConflict(InputSession requesting, SessionPosition target)
    {
        var claim = target.Claim;
        if (claim is not ResourceClaim.View and not ResourceClaim.Selection)
        {
            return false;
        }

        foreach (var other in sessions)
        {
            if (!ReferenceEquals(other, requesting) && other.Position.Claim == claim)
            {
                return true;
            }
        }

        return false;
    }

    internal bool Contains(InputSession session)
    {
        return sessions.Contains(session);
    }

    internal InputSession[] Snapshot( )
    {
        return [.. sessions];
    }

    internal void Clear( )
    {
        sessions.Clear( );
        owners.Clear( );
    }
}
