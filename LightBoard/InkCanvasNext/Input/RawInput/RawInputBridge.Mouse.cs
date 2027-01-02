using System;
using System.Collections.Generic;
using System.Windows;

namespace InkCanvasNext;

internal sealed partial class RawInputBridge
{
    private static readonly List<RawMouseDelta> mouseFrame = [];

    private readonly List<RawMouseDelta> mouseDeltas = [];
    private Point? cursorAnchor;
    private Point? pendingCursor;

    private bool HasMouseDrag => cursorAnchor is not null && owner.MousePointer.IsDown;

    internal void BeginMouse(Point position)
    {
        mouseDeltas.Clear( );
        pendingCursor = null;
        cursorAnchor = position;
    }

    internal void MouseMove(Point position)
    {
        pendingCursor = position;
    }

    internal void FlushMouse(Point position)
    {
        pendingCursor = position;
        DeliverMouse( );
        cursorAnchor = position;
        mouseDeltas.Clear( );
    }

    internal void ResetMouse( )
    {
        mouseDeltas.Clear( );
        pendingCursor = null;
        cursorAnchor = null;
    }

    private static void DrainMouse( )
    {
        if (collector is null)
        {
            return;
        }

        mouseFrame.Clear( );
        while (collector.MouseFrames.TryRead(out var frame))
        {
            mouseFrame.AddRange(frame.Deltas);
        }

        foreach (var bridge in bridges.ToArray( ))
        {
            if (bridge.HasMouseDrag && mouseFrame.Count > 0)
            {
                bridge.mouseDeltas.AddRange(mouseFrame);
            }

            if (bridge.pendingCursor is not null)
            {
                bridge.DeliverMouse( );
            }
        }
    }

    private void DeliverMouse( )
    {
        if (pendingCursor is not { } cursor)
        {
            return;
        }

        pendingCursor = null;
        var anchor = cursorAnchor ?? cursor;
        cursorAnchor = cursor;
        if (!owner.MousePointer.IsDown)
        {
            mouseDeltas.Clear( );
            return;
        }

        var points = mouseDeltas.Count > 0
            ? RawMousePath.Distribute(mouseDeltas, anchor, cursor)
            : [];
        if (points.Count == 0)
        {
            points = [cursor];
        }

        var batch = new List<(Point Position, float Pressure)>(points.Count);
        foreach (var point in points)
        {
            batch.Add((point, InkCanvasNext.DefaultPressure));
        }

        mouseDeltas.Clear( );
        owner.MousePointer.MoveBatch(batch, false);
    }
}
