using System;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;

namespace InkCanvasNext;

// 单指笔画擦：轨迹命中的笔画写入画布共享标记表，抬手时由画布侧提交删除
internal sealed class StrokeEraser(InkCanvasNext owner, InputSession session)
{
    private const double HitViewportDiameter = 1;

    private IncrementalStrokeHitTester? hitTester;

    internal void Begin( )
    {
        var scale = Math.Max(owner.CurrentScale, 0.01);
        var diameter = HitViewportDiameter / scale;
        var shape = new EllipseStylusShape(diameter, diameter);
        hitTester = owner.InkHost.Strokes.GetIncrementalStrokeHitTester(shape);
        hitTester.StrokeHit += OnStrokeHit;
    }

    internal void Append(TouchEventArgs e)
    {
        if (hitTester is null)
        {
            return;
        }

        var canvas = owner.InkHost;
        var points = e.GetIntermediateTouchPoints(canvas);
        foreach (var point in points)
        {
            hitTester.AddPoint(point.Position);
        }

        var current = e.GetTouchPoint(canvas).Position;
        if (points.Count == 0 || points[^1].Position != current)
        {
            hitTester.AddPoint(current);
        }
    }

    internal void Append(Point canvasPoint)
    {
        hitTester?.AddPoint(canvasPoint);
    }

    internal void Cancel( )
    {
        owner.RestoreLineEraseMarks(session);
        DropHitTester( );
    }

    private void DropHitTester( )
    {
        if (hitTester is null)
        {
            return;
        }

        hitTester.StrokeHit -= OnStrokeHit;
        hitTester.EndHitTesting( );
        hitTester = null;
    }

    private void OnStrokeHit(object sender, StrokeHitEventArgs e)
    {
        var stroke = e.HitStroke;
        if (!owner.InkHost.Strokes.Contains(stroke))
        {
            return;
        }

        owner.MarkLineErase(session, stroke);
    }
}
