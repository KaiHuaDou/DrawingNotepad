using System;
using System.Collections.Generic;
using System.Windows;

namespace InkCanvasNext;

// 立体形状的线框轮廓，起点与终点的锚点语义见 ShapeKind 各成员注释
internal static partial class ShapeGeometry
{
    private static ShapePath[] ConePaths(Point apex, Point end, InkCanvasNextOptions options)
    {
        var rx = Math.Abs(end.X - apex.X);
        var ry = rx * InkCanvasNext.SolidRimRatio;
        var baseCenter = new Point(apex.X, end.Y);
        var paths = new List<ShapePath> { SolidPath([apex, ..FrontArc(baseCenter, rx, ry), apex]) };
        if (options.ShapeConeDashed)
        {
            paths.Add(DashedPath(EllipseArc(baseCenter, rx, ry, Math.PI, 2 * Math.PI)));
        }

        return [.. paths];
    }

    private static ShapePath[] CylinderPaths(Point topCenter, Point end, InkCanvasNextOptions options)
    {
        var rx = Math.Abs(end.X - topCenter.X);
        var ry = rx * InkCanvasNext.SolidRimRatio;
        var bottomCenter = new Point(topCenter.X, end.Y);
        var left = new Point(topCenter.X - rx, topCenter.Y);
        var right = new Point(topCenter.X + rx, topCenter.Y);
        // 侧壁沿左棱下行、前半弧到右棱上行，弧取 π 到 0 经过圆心下方
        var paths = new List<ShapePath>
        {
            SolidPath(EllipsePoints(topCenter, rx, ry)),
            SolidPath([left, ..EllipseArc(bottomCenter, rx, ry, Math.PI, 0), right])
        };
        if (options.ShapeCylinderDashed)
        {
            paths.Add(DashedPath(EllipseArc(bottomCenter, rx, ry, Math.PI, 2 * Math.PI)));
        }

        return [.. paths];
    }

    private static ShapePath[] CubePaths(Point start, Point end, InkCanvasNextOptions options)
    {
        var front = new Rect(start, end);
        var depth = Math.Min(front.Width, front.Height) * InkCanvasNext.CubeDepthRatio;
        var backTopLeft = new Point(front.Left + depth, front.Top - depth);
        var backTopRight = new Point(front.Right + depth, front.Top - depth);
        var backBottomRight = new Point(front.Right + depth, front.Bottom - depth);
        var backBottomLeft = new Point(front.Left + depth, front.Bottom - depth);
        var paths = new List<ShapePath>
        {
            SolidPath([front.TopLeft, front.TopRight, front.BottomRight, front.BottomLeft, front.TopLeft]),
            SolidPath([backTopLeft, backTopRight, backBottomRight]),
            SolidPath([front.TopLeft, backTopLeft]),
            SolidPath([front.TopRight, backTopRight]),
            SolidPath([front.BottomRight, backBottomRight])
        };
        if (options.ShapeCubeDashed)
        {
            paths.Add(DashedPath([backTopLeft, backBottomLeft, backBottomRight]));
            paths.Add(DashedPath([front.BottomLeft, backBottomLeft]));
        }

        return [.. paths];
    }
}
