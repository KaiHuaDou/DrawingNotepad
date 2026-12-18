using System;
using System.Windows;

using static InkCanvasNext.Geometry;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    /// <summary>
    /// 当前视口会话的缩放锁；无视口会话时为 None
    /// </summary>
    internal ViewLockKind LockKind => ViewSession?.View?.LockKind ?? ViewLockKind.None;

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
            if (ViewSession is not { View: not null } session)
            {
                return 0;
            }

            var (first, second) = GetMajorTouches(session.Contacts);
            return first is { } a && second is { } b ? Distance(a, b) : 0;
        }
    }

    /// <summary>
    /// 手势基线的两指距离，视口 DIP；建立基线时不足两指为 0
    /// </summary>
    internal double PinchDistance0 => ViewSession?.View?.PinchDistance0 ?? 0;

    /// <summary>
    /// 本次平移的累计手指位移，视口 DIP；从进入视口会话起算，方向与手指移动一致
    /// </summary>
    internal Vector PanDisplacement => ViewSession?.View?.PanDisplacement ?? default;

    private void InitGesture(InputSession session, ViewTransformState state)
    {
        state.Reset( );
        RebaseViewGesture(session, state);
    }

    /// <summary>
    /// 以当前视图与主触点重取基线，保留缩放锁
    /// </summary>
    private void RebaseViewGesture(InputSession session)
    {
        if (session.View is { } state)
        {
            RebaseViewGesture(session, state);
        }
    }

    private void RebaseViewGesture(InputSession session, ViewTransformState state)
    {
        (var first, var second) = GetMajorTouches(session.Contacts);
        if (first is null)
        {
            return;
        }

        state.PanPoint0 = first.Value;
        state.PinchDistance0 = second is null ? 0 : Distance(first.Value, second.Value);
        state.InitialScale = CurrentScale;
        state.PanZoomAnchor = second is null ? first.Value : MidPoint(first.Value, second.Value);
    }

    /// <summary>
    /// 统一视口变换：两指且未锁定时缩放平移，其余情况平移
    /// </summary>
    private void UpdateViewTransform(InputSession session)
    {
        if (session.View is not { } state)
        {
            return;
        }

        (var first, var second) = GetMajorTouches(session.Contacts);
        if (first is null)
        {
            return;
        }

        var fingerCount = CountTouches(session.Contacts).Fingers;
        if (fingerCount == 2 && second is not null && state.LockKind == ViewLockKind.None)
        {
            UpdatePinchTransform(state, first.Value, second.Value);
            return;
        }

        UpdatePanTransform(state, first.Value);
    }

    private void UpdatePinchTransform(ViewTransformState state, Point firstPoint, Point secondPoint)
    {
        var span2 = Distance2(firstPoint, secondPoint);
        var displ2 = Distance2(MidPoint(firstPoint, secondPoint), state.PanZoomAnchor);

        if (displ2 > options.PanZoomDisplaceThreshold2 || span2 < options.PinchLockDistance2)
        {
            state.LockKind = ViewLockKind.Irreversible;
        }

        var current = CurrentView;

        double targetScale;
        if (state.LockKind != ViewLockKind.None)
        {
            targetScale = current.Scale;
        }
        else
        {
            var distance = Math.Sqrt(span2);
            var ratio = state.PinchDistance0 > 0 && distance > 0 ? distance / state.PinchDistance0 : 1.0;
            var k = options.SmoothZoom ? Smooth(ratio, options.SmoothLag) : ratio;

            targetScale = Math.Clamp(state.InitialScale * k, MinScale, MaxScale);
        }

        // 先把基线指位下的内容点钉住，再按两指位移平移：等价于把基线两指映射到当前两指
        var anchor = new Point(state.PanPoint0.X - viewportOrigin.X, state.PanPoint0.Y - viewportOrigin.Y);
        ApplyView(
            current.ZoomAt(anchor, targetScale).Pan(state.PanPoint0 - firstPoint),
            prefetchRightBottom: false,
            prefetchLeftTop: false);

        state.PanPoint0 = firstPoint;
    }

    private void UpdatePanTransform(ViewTransformState state, Point firstPoint)
    {
        // 位移按手指移动方向累计（与 PanBy 的视口增量互为相反数）
        state.PanDisplacement += firstPoint - state.PanPoint0;
        PanBy(state.PanPoint0 - firstPoint);
        state.PanPoint0 = firstPoint;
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
