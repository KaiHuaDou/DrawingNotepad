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

// 手柄命中半径、缩放锚点与选区交互开关

public partial class InkCanvasNext
{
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

        var handle = HitTestHandle(point);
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

    /// <summary>
    /// 严格内部：Rect.Contains 含边界，而手柄压在边界上，边界与外侧留给手柄
    /// </summary>
    private static bool IsStrictlyInside(Rect b, Point p)
    {
        return p.X > b.Left && p.X < b.Right && p.Y > b.Top && p.Y < b.Bottom;
    }

    private SelectionHitResult HitTestHandle(Point p)
    {
        var b = selection.Bounds;
        if (b.IsEmpty || IsStrictlyInside(b, p))
        {
            return SelectionHitResult.None;
        }

        // 命中半径为视口 DIP：除以缩放转内容坐标比较，保持屏幕绝对大小
        var scale = Max(CurrentScale, 1e-6);
        if (Near(p, SelectionVisual.RotateHandleCenter(b, scale), RotateHitScreenRadius / scale))
        {
            return SelectionHitResult.Rotate;
        }
        else if (Near(p, b.TopLeft, HandleHitRadius / scale))
        {
            return SelectionHitResult.TopLeft;
        }
        else if (Near(p, b.TopRight, HandleHitRadius / scale))
        {
            return SelectionHitResult.TopRight;
        }
        else if (Near(p, b.BottomLeft, HandleHitRadius / scale))
        {
            return SelectionHitResult.BottomLeft;
        }
        else if (Near(p, b.BottomRight, HandleHitRadius / scale))
        {
            return SelectionHitResult.BottomRight;
        }
        else if (Near(p, new Point(b.Left + b.Width / 2, b.Top), HandleHitRadius / scale))
        {
            return SelectionHitResult.Top;
        }
        else if (Near(p, new Point(b.Left + b.Width / 2, b.Bottom), HandleHitRadius / scale))
        {
            return SelectionHitResult.Bottom;
        }
        else if (Near(p, new Point(b.Left, b.Top + b.Height / 2), HandleHitRadius / scale))
        {
            return SelectionHitResult.Left;
        }
        else if (Near(p, new Point(b.Right, b.Top + b.Height / 2), HandleHitRadius / scale))
        {
            return SelectionHitResult.Right;
        }
        else
        {
            return SelectionHitResult.None;
        }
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
