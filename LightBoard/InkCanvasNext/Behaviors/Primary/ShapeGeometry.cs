using System;
using System.Windows;

using static InkCanvasNext.Geometry;

namespace InkCanvasNext;

internal static class ShapeGeometry
{
    internal static Point ShapeEnd(ShapeKind kind, Point start, Point end, bool snap)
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

    internal static Point[] ShapeOutline(ShapeKind kind, Point start, Point end)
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
        var snapped = Math.Round(angle / InkCanvasNext.ShapeSnapAngle) * InkCanvasNext.ShapeSnapAngle;
        var length = Math.Sqrt(dx * dx + dy * dy);
        return new Point(start.X + length * Math.Cos(snapped), start.Y + length * Math.Sin(snapped));
    }

    private static Point[] ArrowOutline(Point start, Point end)
    {
        var length = Distance(start, end);
        var angle = AngleFrom(start, end);
        var head = Math.Min(length * InkCanvasNext.ArrowHeadLengthFactor, InkCanvasNext.ArrowHeadMaxLength);
        var left = new Point(
            end.X - head * Math.Cos(angle - InkCanvasNext.ArrowHeadAngle),
            end.Y - head * Math.Sin(angle - InkCanvasNext.ArrowHeadAngle));
        var right = new Point(
            end.X - head * Math.Cos(angle + InkCanvasNext.ArrowHeadAngle),
            end.Y - head * Math.Sin(angle + InkCanvasNext.ArrowHeadAngle));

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
        var points = new Point[InkCanvasNext.CircleSegments + 1];
        for (var i = 0; i <= InkCanvasNext.CircleSegments; i++)
        {
            var angle = 2 * Math.PI * i / InkCanvasNext.CircleSegments;
            points[i] = new Point(center.X + radius * Math.Cos(angle), center.Y + radius * Math.Sin(angle));
        }

        return points;
    }
}
