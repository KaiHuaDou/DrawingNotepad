using System;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void ReleaseAll(InputSession session)
    {
        releasingCaptures = true;
        try
        {
            foreach (var contact in session.Contacts.Values)
            {
                contact.Device.Capture(null);
            }
        }
        finally
        {
            releasingCaptures = false;
        }
    }

    private void RemoveDevice(TouchDevice device)
    {
        if (device is SyntheticTouchDevice pointer && !pointer.IsTouch)
        {
            EndPointerContact(pointer);
        }
        else
        {
            arbiter.End(InputKind.Touch, device.Id);
        }

        if (touches.ContainsKey(device.Id))
        {
            TrackTouchUp(device.Id);
            UnsubscribeDeactivated(device);
            UpdateSessions( );
        }
    }

    private void SubscribeDeactivated(TouchDevice device)
    {
        device.Deactivated -= TouchDeviceDeactivated;
        device.Deactivated += TouchDeviceDeactivated;
    }

    private void TouchDeviceDeactivated(object? o, EventArgs e)
    {
        if (o is not TouchDevice device)
        {
            return;
        }

        RemoveDevice(device);
    }

    /// <summary>
    /// 写入物理触点事实；会话归属与角色由准入/迁移阶段绑定
    /// </summary>
    private void TrackTouchDown(int id, TouchDevice device, Point position, Size size, bool isPalm, long downTick)
    {
        touches[id] = new TouchContact(
            device,
            position,
            size,
            isPalm ? TouchKind.Palm : TouchKind.Finger,
            position,
            downTick,
            0);

        if (!isPalm)
        {
            touchStarts[id] = position;
        }
    }

    private void MarkTouch(int id, bool? joined = null, bool? inBatch = null)
    {
        if (!touches.TryGetValue(id, out var contact))
        {
            return;
        }

        var updated = contact with
        {
            JoinedAreaEraser = joined ?? contact.JoinedAreaEraser,
            InLandingBatch = inBatch ?? contact.InLandingBatch
        };
        touches[id] = updated;
        sessions.Owner(id)?.UpdateContact(id, updated);
    }

    /// <summary>
    /// 把已落下的物理触点加入指定会话
    /// </summary>
    private void AddPointerToSession(InputSession session, int id)
    {
        if (!touches.TryGetValue(id, out var contact) || session.ContainsPointer(id))
        {
            return;
        }

        sessions.AttachPointer(session, id, contact);

        if (!session.ReadOnly
            && session.Tool.IsStamp
            && session.Position.State == SessionState.PrimaryPending
            && session.TryGetPointer(id, out var pointer)
            && TapContactsUnmoved(session))
        {
            pointer.StampArmed = true;
        }

        if (session.Position.Kind == BehaviorKind.ViewTransform)
        {
            RebaseViewGesture(session);
        }
        else if (session.Position.Kind == BehaviorKind.SelectionTransform)
        {
            RefreshSelectionGesture( );
        }
    }

    private bool TapContactsUnmoved(InputSession session)
    {
        foreach (var contact in session.Contacts.Values)
        {
            if (contact.MaxMove2 > options.SimultaneousTouchMoveTolerance2)
            {
                return false;
            }
        }

        return true;
    }

    private void TrackTouchUp(int id)
    {
        FlushSelectionFrame( );

        var hasContact = touches.TryGetValue(id, out var contact);
        var wasFinger = hasContact && !contact.IsPalm;
        var wasDriver = SelectionDriverId == id;
        var owner = sessions.Owner(id);

        touches.Remove(id);
        touchStarts.Remove(id);

        if (touches.Count == 0)
        {
            ResetCoordination( );
        }

        if (owner is null)
        {
            return;
        }

        if (Laser.HasCurrent(id))
        {
            Laser.End(id);
        }

        sessions.DetachPointer(owner, id);

        // 手掌触点不参与手势基线；其移除只影响面积通道，由 UpdateSessions/UpdateAreaEraser 处理
        if (!wasFinger)
        {
            return;
        }

        if (owner.Position.Kind == BehaviorKind.ViewTransform)
        {
            RebaseViewGesture(owner);
        }
        else if (owner.Position.Kind == BehaviorKind.SelectionTransform)
        {
            RefreshSelectionGesture( );

            if (wasDriver)
            {
                RebaseSelectionDriver( );
            }
        }
    }

    private void UnsubscribeDeactivated(TouchDevice device)
    {
        device.Deactivated -= TouchDeviceDeactivated;
    }
}
