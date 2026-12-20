using System.Collections.Generic;
using System.Windows.Ink;

namespace InkCanvasNext;

// 擦除记账：每个擦除会话持有独立开口批次，原生擦除走共享批次
public partial class InkCanvasNext
{
    /// <summary>
    /// 原生擦除的共享批次，非空表示批次还开着
    /// </summary>
    private StrokeChanges? eraseBatch;

    private readonly Dictionary<InputSession, StrokeChanges> eraseBatches = [];

    private InputSession? erasingSession;

    private bool nativeEraseActive;
    private bool nativeEraseChanged;
    private int nativeEraseGeneration;

    internal void BeginEraseRecording(InputSession? session)
    {
        erasingSession = session;
    }

    internal void EndEraseRecording( )
    {
        erasingSession = null;
    }

    internal int BeginNativeErase( )
    {
        nativeEraseGeneration++;
        nativeEraseActive = true;
        nativeEraseChanged = false;
        return nativeEraseGeneration;
    }

    internal bool EndNativeErase(int generation)
    {
        if (generation != nativeEraseGeneration)
        {
            return false;
        }

        var changed = nativeEraseChanged;
        nativeEraseActive = false;
        nativeEraseChanged = false;
        SealEraseBatch( );
        return changed;
    }

    internal void CompleteNativeErase(int generation)
    {
        if (EndNativeErase(generation))
        {
            RaiseOperationCompleted(InkCanvasOperation.Erase);
        }
    }

    /// <summary>
    /// 封口指定会话批次；不指定时封口全部会话与共享批次
    /// </summary>
    private void SealEraseBatch(InputSession? session = null)
    {
        if (session is not null)
        {
            eraseBatches.Remove(session);
            return;
        }

        eraseBatches.Clear( );
        eraseBatch = null;
    }

    private void TrackEraseChange(IReadOnlyList<Stroke> added, IReadOnlyList<Stroke> removed)
    {
        var batch = GetEraseBatch(erasingSession);

        foreach (var stroke in removed)
        {
            batch.TrackRemoved(stroke);
        }

        foreach (var stroke in added)
        {
            batch.TrackAdded(stroke);
        }
    }

    private StrokeChanges GetEraseBatch(InputSession? session)
    {
        if (session is not null)
        {
            if (!eraseBatches.TryGetValue(session, out var existing))
            {
                existing = OpenEraseBatch( );
                eraseBatches[session] = existing;
            }

            return existing;
        }

        return eraseBatch ??= OpenEraseBatch( );
    }

    private StrokeChanges OpenEraseBatch( )
    {
        var batch = new StrokeChanges([], []);
        PushChange(batch);
        return batch;
    }

    private void ResetNativeErase( )
    {
        nativeEraseGeneration++;
        nativeEraseActive = false;
        nativeEraseChanged = false;
    }
}
