using System.Collections.Generic;
using System.Windows.Ink;

namespace InkCanvasNext;

// 擦除记账：每会话周期内累积批次，周期结束或强制封口时入栈
public partial class InkCanvasNext
{
    private readonly Dictionary<InputSession, StrokeChanges> eraseBatches = [];

    private InputSession? erasingSession;

    internal void BeginEraseRecording(InputSession? session)
    {
        erasingSession = session;
    }

    internal void EndEraseRecording( )
    {
        erasingSession = null;
    }

    /// <summary>
    /// 封口指定会话批次；不指定时封口全部会话批次
    /// </summary>
    private void SealEraseBatch(InputSession? session = null)
    {
        if (session is not null)
        {
            SealOneEraseBatch(session);
            return;
        }

        foreach (var active in sessions.Snapshot( ))
        {
            SealOneEraseBatch(active);
        }

        if (eraseBatches.Count == 0)
        {
            return;
        }

        foreach (var pending in new List<InputSession>(eraseBatches.Keys))
        {
            SealOneEraseBatch(pending);
        }
    }

    private void SealOneEraseBatch(InputSession session)
    {
        if (eraseBatches.Remove(session, out var batch) && !batch.IsEmpty)
        {
            PushChange(batch);
        }
    }

    private void TrackEraseChange(InputSession session, Stroke[] added, Stroke[] removed)
    {
        if (added.Length == 0 && removed.Length == 0)
        {
            return;
        }

        var batch = GetEraseBatch(session);

        foreach (var stroke in removed)
        {
            batch.TrackRemoved(stroke);
        }

        foreach (var stroke in added)
        {
            batch.TrackAdded(stroke);
        }
    }

    private StrokeChanges GetEraseBatch(InputSession session)
    {
        if (!eraseBatches.TryGetValue(session, out var existing))
        {
            existing = new StrokeChanges([], []);
            eraseBatches[session] = existing;
            if (Position < history.Count)
            {
                history.Truncate(Position);
                UpdateCanUndoRedo( );
            }
        }

        return existing;
    }

    private void MergeEraseBatch(InputSession target, InputSession other)
    {
        if (!eraseBatches.Remove(other, out var batch) || batch.IsEmpty)
        {
            return;
        }

        GetEraseBatch(target).MergeFrom(batch);
    }
}
