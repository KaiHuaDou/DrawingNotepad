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

        shape.End = ShapeEnd(shape.Kind, shape.Start, point, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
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

        var outline = ShapeOutline(shape.Kind, shape.Start, shape.End);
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

        ShapePreviewPolyline.Points = [.. ShapeOutline(shape.Kind, shape.Start, shape.End)];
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

    private static Point ShapeEnd(ShapeKind kind, Point start, Point end, bool snap)
    {
        if (!snap)
        {
            return end;
        }

        return kind switch
        {
            ShapeKind.Line or ShapeKind.Arrow => SnapAngle(start, end),
            ShapeKind.Rectangle => SquareEnd(start, end),
            _ => end
        };
    }

    private static Point SquareEnd(Point start, Point end)
    {
        var side = Math.Max(Math.Abs(end.X - start.X), Math.Abs(end.Y - start.Y));
        var x = end.X < start.X ? start.X - side : start.X + side;
        var y = end.Y < start.Y ? start.Y - side : start.Y + side;
        return new Point(x, y);
    }

    private static Point SnapAngle(Point start, Point end)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var angle = Math.Atan2(dy, dx);
        var snapped = Math.Round(angle / ShapeSnapAngle) * ShapeSnapAngle;
        var length = Math.Sqrt(dx * dx + dy * dy);
        return new Point(start.X + length * Math.Cos(snapped), start.Y + length * Math.Sin(snapped));
    }

    private static Point[] ShapeOutline(ShapeKind kind, Point start, Point end)
    {
        return kind switch
        {
            ShapeKind.Line => [start, end],
            ShapeKind.Arrow => ArrowOutline(start, end),
            ShapeKind.Rectangle => RectangleOutline(start, end),
            ShapeKind.Circle => CircleOutline(start, end),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "未实现的形状")
        };
    }

    private static Point[] ArrowOutline(Point start, Point end)
    {
        var length = Distance(start, end);
        var angle = AngleFrom(start, end);
        var head = Math.Min(length * ArrowHeadLengthFactor, ArrowHeadMaxLength);
        var left = new Point(
            end.X - head * Math.Cos(angle - ArrowHeadAngle),
            end.Y - head * Math.Sin(angle - ArrowHeadAngle));
        var right = new Point(
            end.X - head * Math.Cos(angle + ArrowHeadAngle),
            end.Y - head * Math.Sin(angle + ArrowHeadAngle));

        return [start, end, left, end, right];
    }

    private static Point[] RectangleOutline(Point start, Point end)
    {
        var rect = new Rect(start, end);
        return [rect.TopLeft, rect.TopRight, rect.BottomRight, rect.BottomLeft, rect.TopLeft];
    }

    private static Point[] CircleOutline(Point center, Point edge)
    {
        var radius = Distance(center, edge);
        var points = new Point[CircleSegments + 1];
        for (var i = 0; i <= CircleSegments; i++)
        {
            var angle = 2 * Math.PI * i / CircleSegments;
            points[i] = new Point(center.X + radius * Math.Cos(angle), center.Y + radius * Math.Sin(angle));
        }

        return points;
    }
}
