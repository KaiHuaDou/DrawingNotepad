using System.Windows;

using static System.Math;
using static InkCanvasNext.Geometry;

namespace InkCanvasNext;

/// <summary>
/// 选区命中部位
/// </summary>
public enum SelectionHitResult
{
    /// <summary>
    /// 未命中
    /// </summary>
    None,
    /// <summary>
    /// 左上角手柄
    /// </summary>
    TopLeft,
    /// <summary>
    /// 上边中点手柄
    /// </summary>
    Top,
    /// <summary>
    /// 右上角手柄
    /// </summary>
    TopRight,
    /// <summary>
    /// 右边中点手柄
    /// </summary>
    Right,
    /// <summary>
    /// 右下角手柄
    /// </summary>
    BottomRight,
    /// <summary>
    /// 下边中点手柄
    /// </summary>
    Bottom,
    /// <summary>
    /// 左下角手柄
    /// </summary>
    BottomLeft,
    /// <summary>
    /// 左边中点手柄
    /// </summary>
    Left,
    /// <summary>
    /// 选区内部
    /// </summary>
    Selection,
    /// <summary>
    /// 旋转手柄
    /// </summary>
    Rotate
}

// 手柄命中、缩放锚点与选区交互开关

public partial class InkCanvasNext
{
    /// <summary>
    /// 手柄判定顺序：边中点先、角后，同距时角覆盖边
    /// </summary>
    private static readonly SelectionHitResult[] Handles =
    [
        SelectionHitResult.Top,
        SelectionHitResult.Right,
        SelectionHitResult.Bottom,
        SelectionHitResult.Left,
        SelectionHitResult.TopLeft,
        SelectionHitResult.TopRight,
        SelectionHitResult.BottomRight,
        SelectionHitResult.BottomLeft
    ];

    /// <summary>
    /// 获取或设置是否允许拖动选区；默认 true
    /// </summary>
    public bool MoveEnabled { get; set; } = true;

    /// <summary>
    /// 获取或设置是否允许缩放选区；默认 true
    /// </summary>
    public bool ResizeEnabled { get; set; } = true;

    /// <summary>
    /// 获取或设置是否允许旋转选区；默认 true
    /// </summary>
    public bool RotateEnabled { get; set; } = true;

    /// <summary>
    /// 判断内容坐标点在选区的哪个部位；无选区或该部位被禁用时返回 None
    /// </summary>
    public SelectionHitResult HitTestSelection(Point point)
    {
        var bounds = selection.Bounds;
        if (bounds.IsEmpty)
        {
            return SelectionHitResult.None;
        }

        var handle = HitTestHandle(point, Max(CurrentScale, 1e-6));
        if (handle == SelectionHitResult.Rotate)
        {
            return RotateEnabled ? handle : SelectionHitResult.None;
        }

        if (handle != SelectionHitResult.None)
        {
            return ResizeEnabled ? handle : SelectionHitResult.None;
        }

        return MoveEnabled && bounds.Contains(point)
            ? SelectionHitResult.Selection
            : SelectionHitResult.None;
    }

    private SelectionHitResult HitTestHandle(Point p, double scale)
    {
        var bounds = selection.Bounds;
        var radius = HandleHitRadius / scale;

        if (Near(p, SelectionVisual.RotateHandleCenter(bounds, ViewportContent, scale), RotateHitScreenRadius / scale))
        {
            return SelectionHitResult.Rotate;
        }

        // 小框的八个命中区互相覆盖，内部留给拖动
        if (Min(bounds.Width, bounds.Height) * scale < SmallSelectionScreenSize)
        {
            return IsStrictlyInside(bounds, p) ? SelectionHitResult.None : NearestHandle(bounds, p, radius, 0);
        }

        return NearestHandle(bounds, p, radius, HandleInnerGrab / scale);
    }

    /// <summary>
    /// 取内容空间距离最近的手柄，距离相等时后遍历的角手柄覆盖边中点；
    /// 触点在框内时只收距边不超过 innerLimit 的部分，其余留给拖动
    /// </summary>
    private static SelectionHitResult NearestHandle(Rect bounds, Point p, double radius, double innerLimit)
    {
        var border = bounds.Contains(p) ? DistanceToBorder(bounds, p) : double.NegativeInfinity;
        if (border > innerLimit)
        {
            return SelectionHitResult.None;
        }

        var best = SelectionHitResult.None;
        var bestDistance2 = radius * radius;

        foreach (var handle in Handles)
        {
            var distance2 = Distance2(p, HandlePoint(handle, bounds));
            if (distance2 <= bestDistance2)
            {
                bestDistance2 = distance2;
                best = handle;
            }
        }

        return best;
    }

    private static double DistanceToBorder(Rect b, Point p)
    {
        return Min(Min(p.X - b.Left, b.Right - p.X), Min(p.Y - b.Top, b.Bottom - p.Y));
    }

    private static Point HandlePoint(SelectionHitResult handle, Rect b)
    {
        var cx = b.Left + b.Width / 2;
        var cy = b.Top + b.Height / 2;
        return handle switch
        {
            SelectionHitResult.TopLeft => b.TopLeft,
            SelectionHitResult.Top => new Point(cx, b.Top),
            SelectionHitResult.TopRight => b.TopRight,
            SelectionHitResult.Right => new Point(b.Right, cy),
            SelectionHitResult.BottomRight => b.BottomRight,
            SelectionHitResult.Bottom => new Point(cx, b.Bottom),
            SelectionHitResult.BottomLeft => b.BottomLeft,
            SelectionHitResult.Left => new Point(b.Left, cy),
            _ => default
        };
    }

    /// <summary>
    /// 严格内部：Rect.Contains 含边界，而手柄压在边界上，边界与外侧留给手柄
    /// </summary>
    private static bool IsStrictlyInside(Rect b, Point p)
    {
        return p.X > b.Left && p.X < b.Right && p.Y > b.Top && p.Y < b.Bottom;
    }

    private static Point GetAnchorFor(SelectionHitResult handle, Rect b)
    {
        var cx = b.Left + b.Width / 2;
        var cy = b.Top + b.Height / 2;
        return handle switch
        {
            SelectionHitResult.TopLeft => b.BottomRight,
            SelectionHitResult.TopRight => b.BottomLeft,
            SelectionHitResult.BottomLeft => b.TopRight,
            SelectionHitResult.BottomRight => b.TopLeft,
            SelectionHitResult.Top => new Point(cx, b.Bottom),
            SelectionHitResult.Bottom => new Point(cx, b.Top),
            SelectionHitResult.Left => new Point(b.Right, cy),
            SelectionHitResult.Right => new Point(b.Left, cy),
            _ => new Point(cx, cy)
        };
    }
}
