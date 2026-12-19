using System.Collections.Generic;

namespace InkCanvasNext;

// 多指橡皮：进入 Active 时把同会话触点按最近间距拆成多个独立橡皮组
public partial class InkCanvasNext
{
    private void SplitEraserGroups(InputSession session)
    {
        if (session.Erase is { SingleGroup: true }
            || session.Position.Kind != BehaviorKind.Erase
            || session.Position.Phase != SessionPhase.Active
            || session.Contacts.Count <= 1)
        {
            return;
        }

        var ids = new List<int>(session.Contacts.Count);
        ids.AddRange(session.Contacts.Keys);

        var groups = session.Contacts.BuildContactGroups(ids, options.PalmMergeDistance2);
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
            newSession.CaptureAll(InnerCanvas);
        }
    }
}
