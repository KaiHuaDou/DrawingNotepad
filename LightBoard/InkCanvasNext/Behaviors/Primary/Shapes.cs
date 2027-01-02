using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

using static InkCanvasNext.Geometry2D;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private SolidColorBrush? shapeBrush;
    private Color shapeBrushColor;
    private readonly Dictionary<ShapeDraft, List<Polyline>> shapePreviews = [];

    private void StartShape(InputSession session, PrimaryState primary, int pointerId, Point point)
    {
        var shape = new ShapeDraft
        {
            PointerId = pointerId,
            Start = point,
            End = point,
            Kind = session.Tool.ShapeKind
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
        HideShapePreview(shape);

        if (Distance(shape.Start, shape.End) < ShapeCommitMinDistance)
        {
            return;
        }

        var attributes = PenAttributes.Clone( );
        attributes.FitToCurve = false;
        attributes.IsHighlighter = false;

        var outlines = ShapeOutlines(shape.Kind, shape.Start, shape.End);

        var strokes = new StrokeCollection( );
        foreach (var path in outlines)
        {
            foreach (var piece in ShapeGeometry.ShapePieces(path))
            {
                var points = new StylusPointCollection(piece.Length);
                foreach (var point in piece)
                {
                    points.Add(new StylusPoint(point.X, point.Y, DefaultPressure));
                }

                strokes.Add(new Stroke(points, attributes));
            }
        }

        // 一次批量加入使 StrokesChanged 只触发一次，全部段合为一步撤销
        InkHost.Strokes.Add(strokes);
    }

    private void CancelShape(InputSession session)
    {
        if (session.Primary is { Shape: { } shape } primary)
        {
            primary.Shape = null;
            HideShapePreview(shape);
        }
    }

    private void CancelShapes( )
    {
        foreach (var session in sessions.All)
        {
            if (session.Primary is { Shape: { } shape } primary)
            {
                primary.Shape = null;
                HideShapePreview(shape);
            }
        }

        foreach (var previews in shapePreviews.Values)
        {
            foreach (var polyline in previews)
            {
                ShapePreviewLayer.Children.Remove(polyline);
            }
        }

        shapePreviews.Clear( );
    }

    private void HideShapePreview(ShapeDraft shape)
    {
        if (!shapePreviews.Remove(shape, out var previews))
        {
            return;
        }

        foreach (var polyline in previews)
        {
            ShapePreviewLayer.Children.Remove(polyline);
        }
    }

    private void ShowShapePreview(ShapeDraft shape)
    {
        var paths = ShapeOutlines(shape.Kind, shape.Start, shape.End);
        var attributes = PenAttributes;
        var thickness = Math.Max(attributes.Width, ShapeMinStrokeWidth);
        var brush = ShapeBrush(attributes.Color);
        DoubleCollection? dash = null;

        if (!shapePreviews.TryGetValue(shape, out var previews))
        {
            previews = [];
            shapePreviews[shape] = previews;
        }

        while (previews.Count < paths.Length)
        {
            var polyline = new Polyline
            {
                StrokeLineJoin = PenLineJoin.Round,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeDashCap = PenLineCap.Round
            };
            previews.Add(polyline);
            ShapePreviewLayer.Children.Add(polyline);
        }

        for (var i = 0; i < previews.Count; i++)
        {
            var polyline = previews[i];
            if (i >= paths.Length)
            {
                polyline.Visibility = Visibility.Collapsed;
                continue;
            }

            var path = paths[i];
            // Polyline 不渲染单点，重复端点借助圆头画出焦点
            polyline.Points = path.Points.Length == 1 ? [path.Points[0], path.Points[0]] : [.. path.Points];
            polyline.Stroke = brush;
            polyline.StrokeThickness = thickness;
            if (path.Dashed && dash is null)
            {
                dash = [with([ShapeDashLength / thickness, ShapeDashGap / thickness])];
            }

            polyline.StrokeDashArray = path.Dashed ? dash : null;
            polyline.Visibility = Visibility.Visible;
        }
    }

    private ShapePath[] ShapeOutlines(ShapeKind kind, Point start, Point end)
    {
        var paths = ShapeGeometry.ShapePaths(kind, start, end, options);
        var marks = ShapeGeometry.ShapeMarks(kind, start, end, options);
        return marks.Length > 0 ? [.. paths, .. marks] : paths;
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
