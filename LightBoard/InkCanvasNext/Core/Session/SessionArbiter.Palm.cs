using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    /// <summary>
    /// 关闭视口变换时逐指独立的会话在达到掌擦触点数后合并为掌擦
    /// </summary>
    private void CoalescePalmEraseSessions( )
    {
        if (options.ViewTransformEnabled
            || Snapshot.IsReadOnly
            || Snapshot.IsSelectionEntry
            || sessions.Count < 2)
        {
            return;
        }

        var fingerSessions = new List<InputSession>(sessions.Count);
        var positions = new List<Point>( );
        var fingerCount = 0;
        foreach (var session in sessions.All)
        {
            if (session.Position.Kind is not (BehaviorKind.Primary or BehaviorKind.Erase)
                || session.Position.IsPalmErase)
            {
                return;
            }

            foreach (var contact in session.Contacts.Values)
            {
                if (contact.IsPalm)
                {
                    return;
                }

                positions.Add(contact.Position);
            }

            fingerCount += session.Contacts.CountTouches( ).Fingers;
            fingerSessions.Add(session);
        }

        if (fingerCount < options.PalmEraseFingers || fingerSessions.Count < 2)
        {
            return;
        }

        var all = fingerSessions.ToArray( );
        if ((!Snapshot.IsErase && !WithinSpacing(positions)) || !AreNearSimultaneous(all))
        {
            return;
        }

        var target = fingerSessions[0];
        foreach (var other in fingerSessions.Skip(1))
        {
            var ids = other.SnapshotPointerIds( );
            Laser.CancelActive(ids);
            foreach (var id in ids)
            {
                if (!touches.TryGetValue(id, out var contact))
                {
                    continue;
                }

                sessions.DetachPointer(other, id);
                sessions.AttachPointer(target, id, contact);
            }

            Transition(other, null);
        }

        ApplyTarget(target, SessionPosition.Erase(SessionPhase.Active, EraseSource.Palm));
    }

    private bool WithinSpacing(List<Point> positions)
    {
        var limit = options.TouchSpacingThreshold2;
        for (var i = 0; i < positions.Count - 1; i++)
        {
            for (var j = i + 1; j < positions.Count; j++)
            {
                if (Geometry2D.Distance2(positions[i], positions[j]) > limit)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
