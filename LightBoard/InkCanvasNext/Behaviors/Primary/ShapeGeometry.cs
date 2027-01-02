using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

using static InkCanvasNext.Geometry2D;

namespace InkCanvasNext;

/// <summary>
/// 形状的一条路径；虚线路径预览显示虚线，提交时按固定段长切分为实段笔画
/// </summary>
internal sealed record ShapePath(Point[] Points, bool Dashed = false);

internal static partial class ShapeGeometry
{
    internal static Point ShapeEnd(ShapeKind kind, Point start, Point end, bool snap)
    {
        if (!snap)
        {
            return end;
        }

        return kind switch
        {
            ShapeKind.Segment or ShapeKind.Arrow or ShapeKind.DashedLine or ShapeKind.Ray or ShapeKind.Line
                => SnapAngle(start, end),
            ShapeKind.Rectangle => SquareEnd(start, end),
            ShapeKind.Cube => SquareEnd(start, end),
            _ => end
        };
    }

    internal static Point[] ShapeOutline(ShapeKind kind, Point start, Point end)
    {
        return kind switch
        {
            ShapeKind.Segment or ShapeKind.DashedLine => [start, end],
            ShapeKind.Arrow => ArrowOutline(start, end),
            ShapeKind.Rectangle => RectangleOutline(start, end),
            ShapeKind.Circle => CircleOutline(start, end),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "未实现的形状")
        };
    }

    internal static ShapePath[] ShapePaths(ShapeKind kind, Point start, Point end, InkCanvasNextOptions options)
    {
        return kind switch
        {
            ShapeKind.DashedLine => [DashedPath([start, end])],
            ShapeKind.CoordinateSystem => [.. CoordinateSystemPaths(start, end).Select(SolidPath)],
            ShapeKind.Ellipse => [SolidPath(EllipsePoints(start, Math.Abs(end.X - start.X), Math.Abs(end.Y - start.Y)))],
            ShapeKind.Hyperbola => [.. HyperbolaPaths(start, end).Select(SolidPath)],
            ShapeKind.Parabola => ParabolaPaths(start, end),
            ShapeKind.Ray => [RayPath(start, end, options.LineScreenLength)],
            ShapeKind.Line => [LinePath(start, end, options.LineScreenLength)],
            ShapeKind.Cone => ConePaths(start, end, options),
            ShapeKind.Cylinder => CylinderPaths(start, end, options),
            ShapeKind.Cube => CubePaths(start, end, options),
            _ => [SolidPath(ShapeOutline(kind, start, end))]
        };
    }

    // 焦点、圆心、渐近线、底面圆心等随形状一起提交与撤销的附加标记
    internal static ShapePath[] ShapeMarks(ShapeKind kind, Point start, Point end, InkCanvasNextOptions options)
    {
        var marks = new List<ShapePath>( );
        if (options.ShapeDrawFocus)
        {
            marks.AddRange(ConicFocuses(kind, start, end));
        }

        if (options.ShapeDrawCenter && kind == ShapeKind.Circle)
        {
            marks.Add(SolidPath([start]));
        }

        if (options.ShapeDrawAsymptote && kind == ShapeKind.Hyperbola)
        {
            marks.AddRange(AsymptotePaths(start, end));
        }

        if (options.ShapeDrawCylinderBaseCenter && kind == ShapeKind.Cylinder)
        {
            marks.Add(SolidPath([new Point(start.X, end.Y)]));
        }

        if (options.ShapeDrawConeBaseCenter && kind == ShapeKind.Cone)
        {
            marks.Add(SolidPath([new Point(start.X, end.Y)]));
        }

        return [.. marks];
    }

    // 虚线路径切分为实段，实线路径原样提交
    internal static Point[][] ShapePieces(ShapePath path)
    {
        return path.Dashed ? DashPolyline(path.Points) : [path.Points];
    }

    private static ShapePath SolidPath(Point[] points)
    {
        return new ShapePath(points);
    }

    private static ShapePath DashedPath(Point[] points)
    {
        return new ShapePath(points, true);
    }

    private static ShapePath[] ConicFocuses(ShapeKind kind, Point start, Point end)
    {
        var a = Math.Abs(end.X - start.X);
        var b = Math.Abs(end.Y - start.Y);
        return kind switch
        {
            ShapeKind.Ellipse => EllipseFocuses(start, a, b),
            ShapeKind.Hyperbola => HyperbolaFocuses(start, a, b),
            ShapeKind.Parabola => [SolidPath([end])],
            _ => []
        };
    }

    private static ShapePath[] EllipseFocuses(Point center, double a, double b)
    {
        var c = Math.Sqrt(Math.Abs(a * a - b * b));
        return a >= b
            ? [SolidPath([new Point(center.X + c, center.Y)]), SolidPath([new Point(center.X - c, center.Y)])]
            : [SolidPath([new Point(center.X, center.Y + c)]), SolidPath([new Point(center.X, center.Y - c)])];
    }

    private static ShapePath[] HyperbolaFocuses(Point center, double a, double b)
    {
        var c = Math.Sqrt(a * a + b * b);
        return [SolidPath([new Point(center.X + c, center.Y)]), SolidPath([new Point(center.X - c, center.Y)])];
    }

    // 渐近线端点取与分支相同的水平延伸，竖直按比例略过分支端点
    private static ShapePath[] AsymptotePaths(Point center, Point end)
    {
        var a = Math.Abs(end.X - center.X);
        var b = Math.Abs(end.Y - center.Y);
        var reachX = a * Math.Cosh(InkCanvasNext.HyperbolaMaxParameter);
        var reachY = b * Math.Cosh(InkCanvasNext.HyperbolaMaxParameter);
        return
        [
            SolidPath([new Point(center.X - reachX, center.Y - reachY), new Point(center.X + reachX, center.Y + reachY)]),
            SolidPath([new Point(center.X - reachX, center.Y + reachY), new Point(center.X + reachX, center.Y - reachY)])
        ];
    }

    // 沿折线按固定实段与间隔切分，段边界落在折线上按比例取点
    internal static Point[][] DashPolyline(Point[] points)
    {
        var pieces = new List<Point[]>( );
        var current = new List<Point> { points[0] };
        var dash = true;
        var remaining = InkCanvasNext.ShapeDashLength;
        for (var i = 1; i < points.Length; i++)
        {
            var a = points[i - 1];
            var b = points[i];
            var length = Distance(a, b);
            while (length > remaining)
            {
                var t = remaining / length;
                var cut = new Point(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
                if (dash)
                {
                    current.Add(cut);
                    pieces.Add([.. current]);
                    current = [cut];
                }
                else
                {
                    current = [cut];
                }

                a = cut;
                length -= remaining;
                dash = !dash;
                remaining = dash ? InkCanvasNext.ShapeDashLength : InkCanvasNext.ShapeDashGap;
            }

            remaining -= length;
            current.Add(b);
        }

        if (dash && current.Count > 1)
        {
            pieces.Add([.. current]);
        }

        return [.. pieces];
    }

    // 抛物线按 t 参数采样：轴向 p·t²、横向 2·p·t，t 取对称范围；轴沿顶点到焦点方向
    private static ShapePath[] ParabolaPaths(Point vertex, Point focus)
    {
        var dx = focus.X - vertex.X;
        var dy = focus.Y - vertex.Y;
        var p = Math.Sqrt(dx * dx + dy * dy);
        var ux = dx / p;
        var uy = dy / p;
        const double maxT = InkCanvasNext.ParabolaMaxParameter;
        var points = new Point[InkCanvasNext.CircleSegments + 1];
        for (var i = 0; i <= InkCanvasNext.CircleSegments; i++)
        {
            var t = -maxT + 2 * maxT * i / InkCanvasNext.CircleSegments;
            var along = p * t * t;
            var side = 2 * p * t;
            points[i] = new Point(vertex.X + ux * along - uy * side, vertex.Y + uy * along + ux * side);
        }

        return [SolidPath(points)];
    }

    private static ShapePath RayPath(Point start, Point end, double length)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var d = Math.Sqrt(dx * dx + dy * dy);
        var ux = dx / d;
        var uy = dy / d;
        var reach = Math.Max(d, length);
        return SolidPath([start, new Point(start.X + ux * reach, start.Y + uy * reach)]);
    }

    private static ShapePath LinePath(Point start, Point end, double length)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var d = Math.Sqrt(dx * dx + dy * dy);
        var ux = dx / d;
        var uy = dy / d;
        var mid = new Point((start.X + end.X) / 2, (start.Y + end.Y) / 2);
        var reach = Math.Max(d, length) / 2;
        return SolidPath(
        [
            new Point(mid.X - ux * reach, mid.Y - uy * reach),
            new Point(mid.X + ux * reach, mid.Y + uy * reach)
        ]);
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

    private static Point[] EllipseArc(Point center, double radiusX, double radiusY, double from, double to)
    {
        var points = new Point[InkCanvasNext.CircleSegments / 2 + 1];
        for (var i = 0; i <= InkCanvasNext.CircleSegments / 2; i++)
        {
            var angle = from + (to - from) * i / (InkCanvasNext.CircleSegments / 2);
            points[i] = new Point(center.X + radiusX * Math.Cos(angle), center.Y + radiusY * Math.Sin(angle));
        }

        return points;
    }

    // 屏幕坐标下 sin 为正落在圆心下方，0 到 π 的弧即朝向观察者的前半椭圆
    private static Point[] FrontArc(Point baseCenter, double rx, double ry)
    {
        return EllipseArc(baseCenter, rx, ry, 0, Math.PI);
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
