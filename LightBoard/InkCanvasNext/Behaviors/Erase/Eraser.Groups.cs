using System.Collections.Generic;

namespace InkCanvasNext;

// 多指橡皮：进入 Active 时把同会话触点按最近间距拆成多个独立橡皮组
public partial class InkCanvasNext
{
    private void SplitEraserGroups(InputSession session)
    {
        if (session.Position.Kind != BehaviorKind.Erase
            || session.Position.Phase != SessionPhase.Active
            || session.Contacts.Count <= 1)
        {
            return;
        }

        var ids = new List<int>(session.Contacts.Count);
        ids.AddRange(session.Contacts.Keys);

        var groups = BuildContactGroups(session, ids);
        if (groups.Count <= 1)
        {
            return;
        }

        for (var i = 1; i < groups.Count; i++)
        {
            var newSession = new InputSession( );
            foreach (var id in groups[i])
            {
                if (!touches.TryGetValue(id, out var contact))
                {
                    continue;
                }

                sessions.DetachPointer(session, id);
                newSession.AddPointer(id, contact);
            }

            if (newSession.Contacts.Count == 0)
            {
                continue;
            }

            StartSession(
                newSession,
                SessionPosition.Erase(SessionPhase.Active, session.Position.Source ?? EraseSource.Tool));
            CaptureAll(newSession);
        }
    }

    private List<List<int>> BuildContactGroups(InputSession session, List<int> ids)
    {
        var groups = new List<List<int>>( );
        var visited = new bool[ids.Count];

        for (var i = 0; i < ids.Count; i++)
        {
            if (visited[i])
            {
                continue;
            }

            var group = new List<int>( );
            var queue = new Queue<int>( );
            visited[i] = true;
            queue.Enqueue(i);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue( );
                group.Add(ids[current]);

                if (!session.Contacts.TryGetValue(ids[current], out var contact))
                {
                    continue;
                }

                for (var j = 0; j < ids.Count; j++)
                {
                    if (visited[j] || !session.Contacts.TryGetValue(ids[j], out var candidate))
                    {
                        continue;
                    }

                    if (Geometry.Distance2(contact.Position, candidate.Position) > options.PalmMergeDistance2)
                    {
                        continue;
                    }

                    visited[j] = true;
                    queue.Enqueue(j);
                }
            }

            groups.Add(group);
        }

        return groups;
    }
}
