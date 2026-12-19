using System;
using System.Windows;

using static InkCanvasNext.Geometry;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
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
        (var first, var second) = session.Contacts.GetMajorTouches( );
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

        (var first, var second) = session.Contacts.GetMajorTouches( );
        if (first is null)
        {
            return;
        }

        var fingerCount = session.Contacts.CountTouches( ).Fingers;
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
            var k = options.SmoothZoom ? ZoomSmoothing.Smooth(ratio, options.SmoothLag) : ratio;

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
}
