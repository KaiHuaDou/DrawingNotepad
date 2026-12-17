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
    /// 本次视口会话的缩放锁
    /// </summary>
    internal ViewLockKind LockKind { get; private set; }

    /// <summary>
    /// 本次视口会话是否已锁定缩放
    /// </summary>
    internal bool ZoomLocked => LockKind != ViewLockKind.None;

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
    /// 本次平移的累计手指位移，视口 DIP；从进入视口会话起算，方向与手指移动一致
    /// </summary>
    internal Vector PanDisplacement { get; private set; }

    private void InitGesture( )
    {
        LockKind = ViewLockKind.None;
        RebaseViewGesture( );
    }

    /// <summary>
    /// 以当前视图与主触点重取基线，保留缩放锁
    /// </summary>
    private void RebaseViewGesture( )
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
    }

    /// <summary>
    /// 统一视口变换：两指且未锁定时缩放平移，其余情况平移
    /// </summary>
    private void UpdateViewTransform( )
    {
        (var first, var second) = GetMajorTouches(touches);
        if (first is null)
        {
            return;
        }

        var fingerCount = CountTouches(touches).Fingers;
        if (fingerCount == 2 && second is not null && LockKind == ViewLockKind.None)
        {
            UpdatePinchTransform(first.Value, second.Value);
            return;
        }

        UpdatePanTransform(first.Value);
    }

    private void UpdatePinchTransform(Point firstPoint, Point secondPoint)
    {
        var span2 = Distance2(firstPoint, secondPoint);
        var displ2 = Distance2(MidPoint(firstPoint, secondPoint), panZoomAnchor);

        if (displ2 > options.PanZoomDisplaceThreshold2 || span2 < options.PinchLockDistance2)
        {
            LockKind = ViewLockKind.Irreversible;
        }

        var current = CurrentView;

        double targetScale;
        if (LockKind != ViewLockKind.None)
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

    private void UpdatePanTransform(Point firstPoint)
    {
        // 位移按手指移动方向累计（与 PanBy 的视口增量互为相反数）
        PanDisplacement += firstPoint - panPoint0;
        PanBy(panPoint0 - firstPoint);
        panPoint0 = firstPoint;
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
