using System;
using System.Collections.Generic;
using System.Diagnostics;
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

            var snapshot = sessions.Snapshot( );
            foreach (var session in snapshot)
            {
                session.ResetPalmState( );
            }

            foreach (var session in snapshot)
            {
                if (sessions.Contains(session))
                {
                    ApplyEdge(session, EdgeId.ResetExit);
                }
            }

            foreach (var session in snapshot)
            {
                session.Contacts.Clear( );
                session.Pointers.Clear( );
            }

            sessions.Clear( );
            touches.Clear( );
            touchStarts.Clear( );
            RestoreAllLineEraseMarks( );
            ResetCoordination( );
            MousePointer.Reset( );
            PenPointer.Reset( );
            HidePenCursor( );
            HideLineEraserCursor( );
            arbiter.Reset( );
            PenInverted = false;
            ReleasePenCapture( );
            CancelSelectionGesture( );
            CancelShapes( );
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

        UpdateErasers(e);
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
        TrackTouchDown(id, e.TouchDevice, touchPoint.Position, touchPoint.Size, isPalm, Stopwatch.GetTimestamp( ));
        SubscribeDeactivated(e.TouchDevice);

        var canvasPos = e.GetTouchPoint(InkHost).Position;
        var admission = AdmitPointer(id, canvasPos);
        UpdateSessions( );
        FormPalmEraseGroups( );
        var owner = sessions.Owner(id) ?? admission.Session;

        e.Handled = RoutePointerDown(owner, id, isPalm, e, admission.JoinedPrimaryActive);
        UpdateErasers(e);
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

        touch = touch with
        {
            Position = touchPoint.Position,
            Size = touchPoint.Size,
            MaxMove2 = Math.Max(touch.MaxMove2, Geometry2D.Distance2(touchPoint.Position, touch.DownPosition))
        };
        touches[id] = touch;

        var owner = sessions.Owner(id);
        owner?.UpdateContact(id, touch);

        // 手掌移动也重评迁移：选区内落掌、绘制结束后滞留的手掌都能在移动时回到正确位置
        if (touch.IsPalm)
        {
            UpdateSessions( );
            e.Handled = true;
            UpdateErasers(e);
            return;
        }

        if (owner is not null)
        {
            DispatchMove(owner, e);
        }

        if (owner is not null && HandlesEvent(owner))
        {
            e.Handled = true;
        }

        UpdateErasers(e);
    }

    /// <summary>
    /// 主操作下的形状路由：形状在途时仅所属指针更新预览并拦截事件
    /// </summary>
    private void UpdateShapeIfActive(InputSession session, TouchEventArgs e)
    {
        if (session.Primary?.Shape is not { } shape || shape.PointerId != e.TouchDevice.Id)
        {
            return;
        }

        UpdateShape(session, shape.PointerId, e.GetTouchPoint(InkHost).Position);
        e.Handled = true;
    }

    /// <summary>
    /// 激光轨迹按指针追加
    /// </summary>
    private void UpdateLaserIfActive(InputSession session, TouchEventArgs e)
    {
        if (!session.Tool.IsLaser)
        {
            return;
        }

        if (Laser.Append(e.TouchDevice.Id, e.GetTouchPoint(InkHost).Position))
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
        var owner = sessions.Owner(id);
        var wasHandled = owner is not null && HandlesEvent(owner);
        var isPalm = touches.IsPalmTouch(id);
        var endedOutput = false;

        if (!isPalm
            && owner is not null
            && owner.Position.Kind == BehaviorKind.Primary
            && owner.Primary is { } primary)
        {
            var position = e.GetTouchPoint(InkHost).Position;

            if (primary.Shape is { } shape && shape.PointerId == id)
            {
                UpdateShape(owner, id, position);
                CommitShape(owner);
                e.Handled = true;
            }

            if (owner.TryGetPointer(id, out var stampPointer)
                && stampPointer.StampArmed
                && TryStamp(owner.Tool, position))
            {
                stampPointer.StampArmed = false;
                e.Handled = true;
            }

            if (Laser.HasCurrent(id))
            {
                if (owner.Tool.IsLaser)
                {
                    Laser.End(id, position);
                }
                else
                {
                    Laser.End(id);
                }

                e.Handled = true;
            }

            if (owner.TryGetPointer(id, out var pointer) && pointer.Primary?.Stroke is { } strokeVisual)
            {
                var atPrevious = touches.TryGetValue(id, out var contact)
                    && e.GetTouchPoint(this).Position == contact.Position;
                strokeVisual.AppendTouchPoints(e, InkHost, atPrevious);
            }

            if (owner.EndPrimaryPointer(id, out var stroke))
            {
                if (stroke is not null)
                {
                    InkHost.Strokes.Add(stroke);
                }

                endedOutput = true;
            }
        }

        if (!isPalm && owner?.StrokeEraser is not null)
        {
            CommitStrokeEraser(owner, e);
            e.Handled = true;
        }

        RemoveDevice(e.TouchDevice);
        e.Handled |= wasHandled || endedOutput;
        UpdateErasers(e);
    }

    private void CanvasTouchLeave(object? o, TouchEventArgs e)
    {
        if (releasingCaptures || e.TouchDevice.Captured == InkHost)
        {
            return;
        }

        RemoveDevice(e.TouchDevice);
        UpdateErasers(e);
    }
}
