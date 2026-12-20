using System;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

using static InkCanvasNext.Geometry;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private SolidColorBrush? shapeBrush;
    private Color shapeBrushColor;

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
        ShapePreviewPolyline.Visibility = Visibility.Collapsed;

        if (Distance(shape.Start, shape.End) < ShapeCommitMinDistance)
        {
            return;
        }

        var attributes = InnerCanvas.DefaultDrawingAttributes.Clone( );
        attributes.FitToCurve = false;
        attributes.IsHighlighter = false;

        var outline = ShapeGeometry.ShapeOutline(shape.Kind, shape.Start, shape.End);
        var points = new StylusPointCollection(outline.Length);
        foreach (var point in outline)
        {
            points.Add(new StylusPoint(point.X, point.Y, DefaultPressure));
        }

        InnerCanvas.Strokes.Add(new Stroke(points, attributes));
    }

    private void CancelShape(InputSession session)
    {
        if (session.Primary is { } primary)
        {
            primary.Shape = null;
        }

        ShapePreviewPolyline.Visibility = Visibility.Collapsed;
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

        ShapePreviewPolyline.Visibility = Visibility.Collapsed;
    }

    private void ShowShapePreview(ShapeDraft shape)
    {
        var attributes = InnerCanvas.DefaultDrawingAttributes;

        ShapePreviewPolyline.Points = [.. ShapeGeometry.ShapeOutline(shape.Kind, shape.Start, shape.End)];
        ShapePreviewPolyline.Stroke = ShapeBrush(attributes.Color);
        ShapePreviewPolyline.StrokeThickness = Math.Max(attributes.Width, ShapeMinStrokeWidth);
        ShapePreviewPolyline.Visibility = Visibility.Visible;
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
