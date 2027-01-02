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
    private readonly HashSet<int> rawOwnedNativeTouchIds = [];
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
            rawOwnedNativeTouchIds.Clear( );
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
        if (releasingCaptures
            || (e.TouchDevice is not SyntheticTouchDevice && rawOwnedNativeTouchIds.Remove(e.TouchDevice.Id)))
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
        // 落在 Raw Input 接管区的新原生触点交由合成触点上报，并先记录占位以防鼠标或笔并发进入
        if (e.TouchDevice is not SyntheticTouchDevice
            && !touches.ContainsKey(e.TouchDevice.Id)
            && rawBridge is { TouchActive: true }
            && rawBridge.OwnsNativeTouch(e.GetTouchPoint(this).Position))
        {
            rawOwnedNativeTouchIds.Add(e.TouchDevice.Id);
            e.Handled = true;
            return;
        }

        CancelEdgeScroll( );
        HidePenCursor( );

        var touchPoint = e.GetTouchPoint(this);

        // 触点集合变化会换掉手势基线：先把合并中的位移按旧触点结清
        FlushSelectionFrame( );

        // 鼠标与手写笔的合成触点不参与手掌分类与触摸仲裁；Raw Input 触摸与原生触摸同样参与
        var isPointer = e.TouchDevice is SyntheticTouchDevice { IsTouch: false };
        var isPalm = !isPointer
            && ShouldTreatAsPalm(touchPoint.Position, touchPoint.Size);

        if (!isPointer)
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
        if (rawOwnedNativeTouchIds.Contains(e.TouchDevice.Id))
        {
            e.Handled = true;
            return;
        }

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

        var id = e.TouchDevice.Id;
        var intermediates = e.GetIntermediateTouchPoints(InkHost);
        if (intermediates.Count > 0)
        {
            var appended = false;
            foreach (var point in intermediates)
            {
                appended |= Laser.Append(id, point.Position);
            }

            e.Handled = appended;
            return;
        }

        if (Laser.Append(id, e.GetTouchPoint(InkHost).Position))
        {
            e.Handled = true;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void CanvasPreviewTouchUp(object? o, TouchEventArgs e)
    {
        if (rawOwnedNativeTouchIds.Remove(e.TouchDevice.Id))
        {
            e.Handled = true;
            return;
        }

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
        if (releasingCaptures
            || e.TouchDevice.Captured == InkHost
            || (e.TouchDevice is not SyntheticTouchDevice && rawOwnedNativeTouchIds.Remove(e.TouchDevice.Id)))
        {
            return;
        }

        RemoveDevice(e.TouchDevice);
        UpdateErasers(e);
    }
}
