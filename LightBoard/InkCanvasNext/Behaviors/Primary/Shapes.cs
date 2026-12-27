using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

using static InkCanvasNext.Geometry;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private SolidColorBrush? shapeBrush;
    private Color shapeBrushColor;
    private readonly List<Polyline> shapePreviews = [];

    private void StartShape(PrimaryState primary, int pointerId, Point point)
    {
        var shape = new ShapeDraft
        {
            PointerId = pointerId,
            Start = point,
            End = point,
            Kind = Snapshot.ShapeKind
        };

        primary.Shape = shape;
        ShowShapePreview(shape);
    }

    private void UpdateShape(InputSession session, int pointerId, Point point)
    {
        if (session.Primary?.Shape is not { } shape || shape.PointerId != pointerId)
        {
            return;
        }

        shape.End = ShapeGeometry.ShapeEnd(shape.Kind, shape.Start, point, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
        ShowShapePreview(shape);
    }

    private void CommitShape(InputSession session)
    {
        if (session.Primary is not { } primary || primary.Shape is not { } shape)
        {
            return;
        }

        primary.Shape = null;
        HideShapePreviews();

        if (Distance(shape.Start, shape.End) < ShapeCommitMinDistance)
        {
            return;
        }

        var attributes = InnerCanvas.DefaultDrawingAttributes.Clone( );
        attributes.FitToCurve = false;
        attributes.IsHighlighter = false;

        var outlines = ShapeOutlines(shape.Kind, shape.Start, shape.End);

        var strokes = new StrokeCollection( );
        foreach (var outline in outlines)
        {
            var points = new StylusPointCollection(outline.Length);
            foreach (var point in outline)
            {
                points.Add(new StylusPoint(point.X, point.Y, DefaultPressure));
            }

            strokes.Add(new Stroke(points, attributes));
        }

        // 一次批量加入使 StrokesChanged 只触发一次，全部段合为一步撤销
        InnerCanvas.Strokes.Add(strokes);
    }

    private void CancelShape(InputSession session)
    {
        if (session.Primary is { } primary)
        {
            primary.Shape = null;
        }

        HideShapePreviews();
    }

    private void CancelShapes( )
    {
        foreach (var session in sessions.All)
        {
            if (session.Primary is { Shape: not null } primary)
            {
                primary.Shape = null;
            }
        }

        HideShapePreviews();
    }

    private void HideShapePreviews( )
    {
        foreach (var polyline in shapePreviews)
        {
            polyline.Visibility = Visibility.Collapsed;
        }
    }

    private void ShowShapePreview(ShapeDraft shape)
    {
        var paths = ShapeOutlines(shape.Kind, shape.Start, shape.End);
        var attributes = InnerCanvas.DefaultDrawingAttributes;
        var thickness = Math.Max(attributes.Width, ShapeMinStrokeWidth);
        var brush = ShapeBrush(attributes.Color);
        var dash = shape.Kind == ShapeKind.DashedLine
            ? new DoubleCollection([ShapeDashLength / thickness, ShapeDashGap / thickness])
            : null;

        while (shapePreviews.Count < paths.Length)
        {
            var polyline = new Polyline
            {
                StrokeLineJoin = PenLineJoin.Round,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeDashCap = PenLineCap.Round
            };
            shapePreviews.Add(polyline);
            ShapePreviewLayer.Children.Add(polyline);
        }

        for (var i = 0; i < shapePreviews.Count; i++)
        {
            var polyline = shapePreviews[i];
            if (i >= paths.Length)
            {
                polyline.Visibility = Visibility.Collapsed;
                continue;
            }

            // Polyline 不渲染单点，重复端点借助圆头画出焦点
            polyline.Points = paths[i].Length == 1 ? [paths[i][0], paths[i][0]] : [.. paths[i]];
            polyline.Stroke = brush;
            polyline.StrokeThickness = thickness;
            polyline.StrokeDashArray = dash;
            polyline.Visibility = Visibility.Visible;
        }
    }

    private Point[][] ShapeOutlines(ShapeKind kind, Point start, Point end)
    {
        var paths = kind == ShapeKind.DashedLine
            ? ShapeGeometry.DashSegments(start, end)
            : ShapeGeometry.ShapePaths(kind, start, end);

        var focuses = options.ShapeDrawFocus
            ? ShapeGeometry.ConicFocuses(kind, start, end)
            : [];

        return focuses.Length > 0 ? [.. paths, .. focuses] : paths;
    }

    private SolidColorBrush ShapeBrush(Color color)
    {
        if (shapeBrush is null || shapeBrushColor != color)
        {
            shapeBrush = new SolidColorBrush(color);
            shapeBrush.Freeze( );
            shapeBrushColor = color;
        }

        return shapeBrush;
    }
}
