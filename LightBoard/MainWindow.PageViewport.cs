using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

using InkCanvasNext;

namespace LightBoard;

public partial class MainWindow
{
    private bool viewportDragging;
    private Point viewportDragOrigin;
    private View viewportDragStart;
    private PreviewFit viewportDragFit;
    private UIElement? viewportMouseSource;
    private UIElement? viewportTouchSource;
    private TouchDevice? viewportTouch;

    private void PageViewportMouseDown(object o, MouseButtonEventArgs e)
    {
        if (o is not Border border || e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        BeginViewportDrag(e.GetPosition(PagePreviewsBox));
        if (!viewportDragging)
        {
            return;
        }

        if (!border.CaptureMouse( ))
        {
            viewportDragging = false;
            return;
        }

        viewportMouseSource = border;
        e.Handled = true;
    }

    private void PageViewportMouseMove(object o, MouseEventArgs e)
    {
        if (!viewportDragging)
        {
            return;
        }

        // 捕获后左键在窗口外松开可能收不到抬起事件，移动里补一次判定
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            EndViewportDrag( );
            return;
        }

        DragViewport(e.GetPosition(PagePreviewsBox));
        e.Handled = true;
    }

    private void PageViewportMouseUp(object o, MouseButtonEventArgs e)
    {
        if (!viewportDragging || e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        EndViewportDrag( );
        e.Handled = true;
    }

    private void PageViewportLostMouseCapture(object o, MouseEventArgs e)
    {
        EndViewportDrag( );
    }

    private void PageViewportTouchDown(object o, TouchEventArgs e)
    {
        if (o is not Border border)
        {
            return;
        }

        // 拖动中后按下的手指一律吞掉，列表不得开始纵向平移
        if (viewportDragging)
        {
            e.Handled = true;
            return;
        }

        BeginViewportDrag(e.GetTouchPoint(PagePreviewsBox).Position);
        if (!viewportDragging)
        {
            return;
        }

        if (!border.CaptureTouch(e.TouchDevice))
        {
            viewportDragging = false;
            return;
        }

        viewportTouchSource = border;
        viewportTouch = e.TouchDevice;
        e.Handled = true;
    }

    private void PageViewportTouchMove(object o, TouchEventArgs e)
    {
        if (!viewportDragging || e.TouchDevice != viewportTouch)
        {
            return;
        }

        DragViewport(e.GetTouchPoint(PagePreviewsBox).Position);
        e.Handled = true;
    }

    private void PageViewportTouchUp(object o, TouchEventArgs e)
    {
        if (e.TouchDevice != viewportTouch)
        {
            return;
        }

        EndViewportDrag( );
        e.Handled = true;
    }

    private void PageViewportLostTouchCapture(object o, TouchEventArgs e)
    {
        EndViewportDrag( );
    }

    /// <summary>
    /// 把主画布当前视图与视口尺寸写到当前页
    /// </summary>
    internal void SyncCurrentPageViewport( )
    {
        // 测试宿主清空页集合后，尺寸变化仍可能走到这里
        if (BoardState.PageIndex < 0)
        {
            return;
        }

        var page = BoardState.CurrentPage;
        page.Scale = CanvasNext.CurrentScale;
        page.OffsetX = CanvasNext.OffsetX;
        page.OffsetY = CanvasNext.OffsetY;
        page.ViewportSize = CanvasNext.ViewportSize;
    }

    /// <summary>
    /// 开始拖动视口框；origin 为列表坐标系中的按下位置
    /// </summary>
    internal void BeginViewportDrag(Point origin)
    {
        if (BoardState.PageIndex < 0 || BoardState.CurrentPage.Preview.Fit is not { } fit)
        {
            return;
        }

        viewportDragging = true;
        viewportDragOrigin = origin;
        viewportDragStart = new View(CanvasNext.CurrentScale, CanvasNext.OffsetX, CanvasNext.OffsetY);
        viewportDragFit = fit;
    }

    /// <summary>
    /// 按按下点到 current 的总位移平移视口；越界后指针回到边界内才重新跟手
    /// </summary>
    internal void DragViewport(Point current)
    {
        if (!viewportDragging)
        {
            return;
        }

        var delta = current - viewportDragOrigin;
        var ratio = viewportDragStart.Scale / viewportDragFit.Scale;
        var target = viewportDragStart with
        {
            OffsetX = viewportDragStart.OffsetX + delta.X * ratio,
            OffsetY = viewportDragStart.OffsetY + delta.Y * ratio
        };

        CanvasNext.PanViewport(new Vector(target.OffsetX - CanvasNext.OffsetX, target.OffsetY - CanvasNext.OffsetY));
    }

    /// <summary>
    /// 结束拖动并释放捕获；翻页与捕获被外部抢走时也经过这里
    /// </summary>
    internal void EndViewportDrag( )
    {
        if (!viewportDragging)
        {
            return;
        }

        viewportDragging = false;
        viewportMouseSource?.ReleaseMouseCapture( );

        if (viewportTouchSource is { } source && viewportTouch is { } touch)
        {
            source.ReleaseTouchCapture(touch);
        }

        viewportMouseSource = null;
        viewportTouchSource = null;
        viewportTouch = null;
    }
}
