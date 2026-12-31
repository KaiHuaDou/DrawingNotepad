using System.Collections.Generic;
using System.Windows.Ink;
using System.Windows.Media;

namespace InkCanvasNext;

internal sealed class LineEraseMark(
    DrawingAttributes original,
    DrawingAttributes dimmed,
    HashSet<InputSession> sessions)
{
    internal DrawingAttributes Original { get; } = original;

    internal DrawingAttributes Dimmed { get; } = dimmed;

    internal HashSet<InputSession> Sessions { get; } = sessions;
}

// 线擦共享标记表：多线擦同时标记同一笔时只减半一次，撤销记录保留原始属性
public partial class InkCanvasNext
{
    private readonly OrderedDictionary<Stroke, LineEraseMark> lineEraseMarks = [];

    internal void MarkLineErase(InputSession session, Stroke stroke)
    {
        if (lineEraseMarks.TryGetValue(stroke, out var existing))
        {
            existing.Sessions.Add(session);
            return;
        }

        var original = stroke.DrawingAttributes;
        var dimmed = original.Clone( );
        var color = dimmed.Color;
        dimmed.Color = Color.FromArgb((byte) (color.A / 2), color.R, color.G, color.B);
        var mark = new LineEraseMark(original, dimmed, [session]);
        lineEraseMarks.Add(stroke, mark);
        stroke.DrawingAttributes = dimmed;
    }

    internal void RestoreLineEraseMarks(InputSession session)
    {
        List<Stroke>? empty = null;
        foreach (var (stroke, mark) in lineEraseMarks)
        {
            if (!mark.Sessions.Remove(session))
            {
                continue;
            }

            if (mark.Sessions.Count > 0)
            {
                continue;
            }

            stroke.DrawingAttributes = mark.Original;
            (empty ??= []).Add(stroke);
        }

        if (empty is null)
        {
            return;
        }

        foreach (var stroke in empty)
        {
            lineEraseMarks.Remove(stroke);
        }
    }

    internal List<Stroke> CommitLineEraseMarks(InputSession session)
    {
        var strokes = new List<Stroke>( );
        List<Stroke>? empty = null;
        foreach (var (stroke, mark) in lineEraseMarks)
        {
            if (!mark.Sessions.Remove(session))
            {
                continue;
            }

            var hasOthers = mark.Sessions.Count > 0;
            if (!InkHost.Strokes.Contains(stroke))
            {
                if (!hasOthers)
                {
                    stroke.DrawingAttributes = mark.Original;
                    (empty ??= []).Add(stroke);
                }

                continue;
            }

            stroke.DrawingAttributes = mark.Original;
            strokes.Add(stroke);
            if (!hasOthers)
            {
                (empty ??= []).Add(stroke);
            }
        }

        if (empty is not null)
        {
            foreach (var stroke in empty)
            {
                lineEraseMarks.Remove(stroke);
            }
        }

        return strokes;
    }

    internal void RefreshLineEraseMarks( )
    {
        foreach (var (stroke, mark) in lineEraseMarks)
        {
            if (mark.Sessions.Count > 0 && InkHost.Strokes.Contains(stroke))
            {
                stroke.DrawingAttributes = mark.Dimmed;
            }
        }
    }

    internal void RestoreAllLineEraseMarks( )
    {
        foreach (var (stroke, mark) in lineEraseMarks)
        {
            stroke.DrawingAttributes = mark.Original;
        }

        lineEraseMarks.Clear( );
    }
}
