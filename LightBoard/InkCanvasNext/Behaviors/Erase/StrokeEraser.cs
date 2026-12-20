using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace InkCanvasNext;

// 单指笔画擦：轨迹命中的笔画改写为半透明，抬手时由画布侧提交删除
internal sealed class StrokeEraser(InkCanvasNext owner)
{
    private const double HitViewportDiameter = 1;

    private readonly OrderedDictionary<Stroke, DrawingAttributes> marked = [];
    private IncrementalStrokeHitTester? hitTester;

    internal void Begin( )
    {
        var scale = Math.Max(owner.CurrentScale, 0.01);
        var diameter = HitViewportDiameter / scale;
        var shape = new EllipseStylusShape(diameter, diameter);
        hitTester = owner.InnerCanvas.Strokes.GetIncrementalStrokeHitTester(shape);
        hitTester.StrokeHit += OnStrokeHit;
    }

    internal void Append(TouchEventArgs e)
    {
        if (hitTester is null)
        {
            return;
        }

        var canvas = owner.InnerCanvas;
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
        RestoreMarked( );
    }

    internal List<Stroke> RestoreMarked( )
    {
        var strokes = new List<Stroke>(marked.Count);
        foreach (var (stroke, original) in marked)
        {
            stroke.DrawingAttributes = original;
            if (owner.InnerCanvas.Strokes.Contains(stroke))
            {
                strokes.Add(stroke);
            }
        }

        marked.Clear( );
        DropHitTester( );
        return strokes;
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
        if (marked.ContainsKey(stroke) || !owner.InnerCanvas.Strokes.Contains(stroke))
        {
            return;
        }

        var original = stroke.DrawingAttributes;
        var dimmed = original.Clone( );
        var color = dimmed.Color;
        dimmed.Color = Color.FromArgb((byte) (color.A / 2), color.R, color.G, color.B);
        marked.Add(stroke, original);
        stroke.DrawingAttributes = dimmed;
    }
}
