using System;
using System.Collections.Generic;
using System.Windows;

using static InkCanvasNext.Geometry2D;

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
            ShapeKind.Line or ShapeKind.Arrow or ShapeKind.DashedLine => SnapAngle(start, end),
            ShapeKind.Rectangle => SquareEnd(start, end),
            _ => end
        };
    }

    internal static Point[] ShapeOutline(ShapeKind kind, Point start, Point end)
    {
        return kind switch
        {
            ShapeKind.Line or ShapeKind.DashedLine => [start, end],
            ShapeKind.Arrow => ArrowOutline(start, end),
            ShapeKind.Rectangle => RectangleOutline(start, end),
            ShapeKind.Circle => CircleOutline(start, end),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "未实现的形状")
        };
    }

    internal static Point[][] ShapePaths(ShapeKind kind, Point start, Point end)
    {
        return kind switch
        {
            ShapeKind.CoordinateSystem => CoordinateSystemPaths(start, end),
            ShapeKind.Ellipse => [EllipsePoints(start, Math.Abs(end.X - start.X), Math.Abs(end.Y - start.Y))],
            ShapeKind.Hyperbola => HyperbolaPaths(start, end),
            _ => [ShapeOutline(kind, start, end)]
        };
    }

    internal static Point[][] ConicFocuses(ShapeKind kind, Point start, Point end)
    {
        var a = Math.Abs(end.X - start.X);
        var b = Math.Abs(end.Y - start.Y);
        return kind switch
        {
            ShapeKind.Ellipse => EllipseFocuses(start, a, b),
            ShapeKind.Hyperbola => HyperbolaFocuses(start, a, b),
            _ => []
        };
    }

    private static Point[][] EllipseFocuses(Point center, double a, double b)
    {
        var c = Math.Sqrt(Math.Abs(a * a - b * b));
        return a >= b
            ? [[new Point(center.X + c, center.Y)], [new Point(center.X - c, center.Y)]]
            : [[new Point(center.X, center.Y + c)], [new Point(center.X, center.Y - c)]];
    }

    private static Point[][] HyperbolaFocuses(Point center, double a, double b)
    {
        var c = Math.Sqrt(a * a + b * b);
        return [[new Point(center.X + c, center.Y)], [new Point(center.X - c, center.Y)]];
    }

    internal static Point[][] DashSegments(Point start, Point end)
    {
        var length = Distance(start, end);
        if (length <= 0)
        {
            return [];
        }

        var dx = (end.X - start.X) / length;
        var dy = (end.Y - start.Y) / length;
        const double period = InkCanvasNext.ShapeDashLength + InkCanvasNext.ShapeDashGap;
        var segments = new List<Point[]>( );
        for (var offset = 0.0; offset < length; offset += period)
        {
            var stop = Math.Min(offset + InkCanvasNext.ShapeDashLength, length);
            segments.Add([
                new Point(start.X + dx * offset, start.Y + dy * offset),
                new Point(start.X + dx * stop, start.Y + dy * stop)
            ]);
        }

        return [.. segments];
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
        var head = Math.Min(Distance(start, end) * InkCanvasNext.ArrowHeadLengthFactor, InkCanvasNext.ArrowHeadMaxLength);
        var (left, right) = ArrowWings(end, AngleFrom(start, end), head);
        return [start, end, left, end, right];
    }

    private static (Point Left, Point Right) ArrowWings(Point tip, double angle, double head)
    {
        var left = new Point(
            tip.X - head * Math.Cos(angle - InkCanvasNext.ArrowHeadAngle),
            tip.Y - head * Math.Sin(angle - InkCanvasNext.ArrowHeadAngle));
        var right = new Point(
            tip.X - head * Math.Cos(angle + InkCanvasNext.ArrowHeadAngle),
            tip.Y - head * Math.Sin(angle + InkCanvasNext.ArrowHeadAngle));
        return (left, right);
    }

    private static Point[] RectangleOutline(Point start, Point end)
    {
        var rect = new Rect(start, end);
        return [rect.TopLeft, rect.TopRight, rect.BottomRight, rect.BottomLeft, rect.TopLeft];
    }

    private static Point[] CircleOutline(Point center, Point edge)
    {
        var radius = Distance(center, edge);
        return EllipsePoints(center, radius, radius);
    }

    private static Point[] EllipsePoints(Point center, double radiusX, double radiusY)
    {
        var points = new Point[InkCanvasNext.CircleSegments + 1];
        for (var i = 0; i <= InkCanvasNext.CircleSegments; i++)
        {
            var angle = 2 * Math.PI * i / InkCanvasNext.CircleSegments;
            points[i] = new Point(center.X + radiusX * Math.Cos(angle), center.Y + radiusY * Math.Sin(angle));
        }

        return points;
    }

    private static Point[][] CoordinateSystemPaths(Point origin, Point end)
    {
        var halfX = Math.Abs(end.X - origin.X);
        var halfY = Math.Abs(end.Y - origin.Y);
        var headX = Math.Min(halfX * InkCanvasNext.ArrowHeadLengthFactor, InkCanvasNext.ArrowHeadMaxLength);
        var headY = Math.Min(halfY * InkCanvasNext.ArrowHeadLengthFactor, InkCanvasNext.ArrowHeadMaxLength);
        var xTip = new Point(origin.X + halfX, origin.Y);
        var yTip = new Point(origin.X, origin.Y - halfY);
        var (xLeft, xRight) = ArrowWings(xTip, 0, headX);
        var (yLeft, yRight) = ArrowWings(yTip, -Math.PI / 2, headY);

        return
        [
            [new Point(origin.X - halfX, origin.Y), xTip],
            [new Point(origin.X, origin.Y + halfY), yTip],
            [xLeft, xTip, xRight],
            [yLeft, yTip, yRight]
        ];
    }

    private static Point[][] HyperbolaPaths(Point center, Point end)
    {
        var a = Math.Abs(end.X - center.X);
        var b = Math.Abs(end.Y - center.Y);
        const double maxT = InkCanvasNext.HyperbolaMaxParameter;
        var right = new Point[InkCanvasNext.CircleSegments + 1];
        var left = new Point[InkCanvasNext.CircleSegments + 1];
        for (var i = 0; i <= InkCanvasNext.CircleSegments; i++)
        {
            var t = -maxT + 2 * maxT * i / InkCanvasNext.CircleSegments;
            var x = a * Math.Cosh(t);
            var y = b * Math.Sinh(t);
            right[i] = new Point(center.X + x, center.Y + y);
            left[i] = new Point(center.X - x, center.Y + y);
        }

        return [right, left];
    }
}
