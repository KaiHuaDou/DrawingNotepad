using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private readonly OrderedDictionary<int, TouchContact> touches = [with(20)];
    private readonly Dictionary<int, Point> touchStarts = [];
    private bool releasingCaptures;

    internal int ActiveTouchCount => touches.Count;

    /// <summary>
    /// 重置触摸输入状态：释放全部触摸捕获、清空触点并取消进行中的手势
    /// </summary>
    public void ResetTouchState( )
    {
        // 合并中的位移按当前触点结清，否则重置会吞掉最后一帧
        FlushSelectionFrame( );

        releasingCaptures = true;
        try
        {
            foreach (var contact in touches.Values)
            {
                UnsubscribeDeactivated(contact.Device);
                contact.Device.Capture(null);
            }

            touches.Clear( );
            touchStarts.Clear( );
            Session?.Pointers.Clear( );
            ResetPalmState( );
            MousePointer.Reset( );
            PenPointer.Reset( );
            HidePenCursor( );
            arbiter.Reset( );
            PenInverted = false;
            ReleasePenCapture( );
            if (Session is not null)
            {
                Transition(Session, null);
            }

            InnerCanvas.AbortWetInk( );
            CancelSelectionGesture( );
            CancelShape( );
            CancelEdgeScroll( );
        }
        finally
        {
            releasingCaptures = false;
        }
    }

    private void CanvasLostTouchCapture(object? o, TouchEventArgs e)
    {
        if (releasingCaptures)
        {
            return;
        }

        RemoveDevice(e.TouchDevice);

        if (e.TouchDevice is SyntheticTouchDevice pointer)
        {
            pointer.Reset( );
        }

        UpdateAreaEraser( );
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void CanvasPreviewTouchDown(object? o, TouchEventArgs e)
    {
        CancelEdgeScroll( );
        HidePenCursor( );

        var touchPoint = e.GetTouchPoint(this);

        // 触点集合变化会换掉手势基线：先把合并中的位移按旧触点结清
        FlushSelectionFrame( );

        // 先分类再仲裁：手掌落下前要提交在绘笔迹，其他触摸维持原有的 CancelLower 丢弃行为
        var isPalm = e.TouchDevice is not SyntheticTouchDevice
            && ShouldTreatAsPalm(touchPoint.Position, touchPoint.Size);

        if (e.TouchDevice is not SyntheticTouchDevice)
        {
            if (arbiter.TouchCount == 0)
            {
                if (isPalm)
                {
                    FlushCurrent( );
                }

                CancelLower(InputKind.Touch);
            }

            arbiter.Begin(InputKind.Touch, e.TouchDevice.Id);
        }

        var id = e.TouchDevice.Id;
        var wasPrimaryActive = Session is { Kind: BehaviorKind.Primary, Phase: SessionPhase.Active };
        TrackTouchDown(id, e.TouchDevice, touchPoint.Position, touchPoint.Size, isPalm);
        SubscribeDeactivated(e.TouchDevice);
        UpdateSession( );

        // 接管判定由 HandlesEvent 统一给出；手掌触点在普通绘制上下文也需要拦截，避免落墨
        e.Handled = HandlesEvent(Session) || isPalm;

        if (!isPalm)
        {
            if (IsSelectionSession)
            {
                // 选区手势中新落的手指同样要捕获，否则移出画布边界会触发 TouchLeave 被移除
                e.TouchDevice.Capture(InnerCanvas);
            }
            else if (wasPrimaryActive
                && Session is { Kind: BehaviorKind.Primary, Phase: SessionPhase.Active, Primary: { } activePrimary })
            {
                e.TouchDevice.Capture(InnerCanvas);
                JoinPrimaryPointer(activePrimary, id, e.GetTouchPoint(InnerCanvas).Position);
                e.Handled = true;
            }
            else if (Session is { Kind: BehaviorKind.Primary, Phase: SessionPhase.Pending, Primary: { } pendingPrimary })
            {
                if (Snapshot.IsShape && pendingPrimary.Shape is null)
                {
                    StartShape(pendingPrimary, id, e.GetTouchPoint(InnerCanvas).Position);
                    e.TouchDevice.Capture(InnerCanvas);
                    e.Handled = true;
                }
                else if (Snapshot.IsLaser)
                {
                    Laser.Start(id, InnerCanvas.DefaultDrawingAttributes, e.GetTouchPoint(InnerCanvas).Position);
                    e.TouchDevice.Capture(InnerCanvas);
                    e.Handled = true;
                }
            }
        }

        UpdateAreaEraser( );
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void CanvasPreviewTouchMove(object? o, TouchEventArgs e)
    {
        var touchPoint = e.GetTouchPoint(this);
        var id = e.TouchDevice.Id;

        if (!touches.TryGetValue(id, out var touch))
        {
            return;
        }

        touch = touch with { Position = touchPoint.Position, Size = touchPoint.Size };
        touches[id] = touch;

        // 手掌移动也重评迁移：选区内落掌、绘制结束后滞留的手掌都能在移动时回到正确位置
        if (touch.IsPalm)
        {
            UpdateSession( );
            e.Handled = true;
            UpdateAreaEraser( );
            return;
        }

        DispatchMove(e);

        if (HandlesEvent(Session))
        {
            e.Handled = true;
        }

        UpdateAreaEraser( );
    }

    /// <summary>
    /// 主操作下的形状路由：形状在途时仅所属指针更新预览并拦截事件
    /// </summary>
    private void UpdateShapeIfActive(TouchEventArgs e)
    {
        if (Session is not { Kind: BehaviorKind.Primary, Primary.Shape: { } shape }
            || shape.PointerId != e.TouchDevice.Id)
        {
            return;
        }

        UpdateShape(shape.PointerId, e.GetTouchPoint(InnerCanvas).Position);
        e.Handled = true;
    }

    /// <summary>
    /// 激光轨迹按指针追加
    /// </summary>
    private void UpdateLaserIfActive(TouchEventArgs e)
    {
        if (!Snapshot.IsLaser)
        {
            return;
        }

        if (Laser.Append(e.TouchDevice.Id, e.GetTouchPoint(InnerCanvas).Position))
        {
            e.Handled = true;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void CanvasPreviewTouchUp(object? o, TouchEventArgs e)
    {
        // 触点马上会被移除，合并中的位移要用抬起位置先结清
        FlushSelectionFrame( );

        var id = e.TouchDevice.Id;
        var wasHandled = HandlesEvent(Session);
        var isPalm = IsPalmTouch(touches, id);
        var endedOutput = false;

        if (!isPalm && Session is { Kind: BehaviorKind.Primary, Primary: { } primary })
        {
            var position = e.GetTouchPoint(InnerCanvas).Position;

            if (primary.Shape is { } shape && shape.PointerId == id)
            {
                UpdateShape(id, position);
                CommitShape( );
                e.Handled = true;
            }

            if (primary.StampArmed && TryStamp(position))
            {
                e.Handled = true;
            }

            if (Laser.HasCurrent(id))
            {
                if (Snapshot.IsLaser)
                {
                    Laser.End(id, position);
                }
                else
                {
                    Laser.End(id);
                }

                e.Handled = true;
            }

            endedOutput = EndPrimaryPointer(primary, id);
        }

        RemoveDevice(e.TouchDevice);
        e.Handled |= wasHandled || endedOutput;
        UpdateAreaEraser( );
    }

    private void CanvasTouchLeave(object? o, TouchEventArgs e)
    {
        if (releasingCaptures || e.TouchDevice.Captured == InnerCanvas)
        {
            return;
        }

        RemoveDevice(e.TouchDevice);
        UpdateAreaEraser( );
    }
}
