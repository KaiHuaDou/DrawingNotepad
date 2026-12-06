using System;
using System.Windows;

using static InkCanvasNext.Geometry;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private Point panPoint0;

    private Point panZoomAnchor;

    private double initialScale = 1.0;

    /// <summary>
    /// 本次手势是否已锁定缩放：两指位移或指距越过阈值后只平移不缩放
    /// </summary>
    internal bool ZoomLocked { get; private set; }

    /// <summary>
    /// 当前两指距离，视口 DIP；不足两指时为 0
    /// </summary>
    internal double PinchDistance
    {
        get
        {
            var (first, second) = GetMajorTouches(touches);
            return first is { } a && second is { } b ? Distance(a, b) : 0;
        }
    }

    /// <summary>
    /// 手势基线的两指距离，视口 DIP；建立基线时不足两指为 0
    /// </summary>
    internal double PinchDistance0 { get; private set; }

    /// <summary>
    /// 本次平移的累计手指位移，视口 DIP；从进入平移组起算，方向与手指移动一致
    /// </summary>
    internal Vector PanDisplacement { get; private set; }

    private void InitGesture( )
    {
        (var first, var second) = GetMajorTouches(touches);
        if (first is null)
        {
            return;
        }

        panPoint0 = first.Value;
        PinchDistance0 = second is null ? 0 : Distance(first.Value, second.Value);
        initialScale = CurrentScale;
        panZoomAnchor = second is null ? first.Value : MidPoint(first.Value, second.Value);
        ZoomLocked = false;
    }

    private void PanZoom( )
    {
        (var first, var second) = GetMajorTouches(touches);
        var firstPoint = first!.Value;

        var span2 = second is null ? 0.0 : Distance2(firstPoint, second.Value);
        var displ2 = second is null ? 0.0 : Distance2(MidPoint(firstPoint, second.Value), panZoomAnchor);

        if (!ZoomLocked && (displ2 > options.PanZoomDisplaceThreshold2 || span2 < options.PinchLockDistance2))
        {
            ZoomLocked = true;
        }

        var current = CurrentView;

        double targetScale;
        if (ZoomLocked)
        {
            targetScale = current.Scale;
        }
        else
        {
            var distance = Math.Sqrt(span2);
            var ratio = PinchDistance0 > 0 && distance > 0 ? distance / PinchDistance0 : 1.0;
            var k = options.SmoothZoom ? Smooth(ratio, options.SmoothLag) : ratio;

            targetScale = Math.Clamp(initialScale * k, MinScale, MaxScale);
        }

        // 先把基线指位下的内容点钉住，再按两指位移平移：等价于把基线两指映射到当前两指
        var anchor = new Point(panPoint0.X - viewportOrigin.X, panPoint0.Y - viewportOrigin.Y);
        ApplyView(
            current.ZoomAt(anchor, targetScale).Pan(panPoint0 - firstPoint),
            prefetchRightBottom: false,
            prefetchLeftTop: false);

        panPoint0 = firstPoint;
    }

    private void Pan( )
    {
        (var first, _) = GetMajorTouches(touches);
        if (first is null)
        {
            return;
        }

        // 位移按手指移动方向累计（与 PanBy 的视口增量互为相反数）
        PanDisplacement += first.Value - panPoint0;
        PanBy(panPoint0 - first.Value);
        panPoint0 = first.Value;
    }

    /// <summary>
    /// 平移视图：偏移加 delta，越界部分不保留
    /// </summary>
    private void PanBy(Vector delta)
    {
        ApplyView(CurrentView.Pan(delta), prefetchRightBottom: false, prefetchLeftTop: false);
    }

    /// <summary>
    /// 双指缩放的指距比映射：微小变化被抑制，变化越大越接近原比例
    /// </summary>
    /// <param name="ratio">当前指距与基线指距之比，须大于 0</param>
    /// <param name="lag">最大乘性滞后，大于 0；为 0 时按原比例输出</param>
    internal static double Smooth(double ratio, double lag)
    {
        if (lag <= 0)
        {
            return ratio;
        }

        var z = Math.Log(ratio);
        return Math.Exp(z - lag * Math.Tanh(z / lag));
    }
}
