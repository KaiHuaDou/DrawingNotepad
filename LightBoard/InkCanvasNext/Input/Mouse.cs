using System;

using System.Windows;
using System.Windows.Input;

namespace InkCanvasNext;

internal enum WheelCommand
{
    None,
    Zoom,
    Horizontal,
    Vertical
}

internal static class WheelResolver
{
    internal static WheelCommand Resolve(MouseWheelAction action, ModifierKeys modifiers)
    {
        if (action == MouseWheelAction.None)
        {
            return WheelCommand.None;
        }

        if (modifiers.HasFlag(ModifierKeys.Control))
        {
            return WheelCommand.Zoom;
        }

        if (modifiers.HasFlag(ModifierKeys.Alt))
        {
            return WheelCommand.Horizontal;
        }

        return action == MouseWheelAction.Zoom ? WheelCommand.Zoom : WheelCommand.Vertical;
    }
}

// 鼠标输入路径：可写时经 SyntheticTouchDevice 进入触摸状态机，
// 另有滚轮缩放与横滚；落章统一在抬手位置发生（与触摸一致）
public partial class InkCanvasNext
{
    internal SyntheticTouchDevice MousePointer { get; }

    private bool mouseCaptured;

    private void CanvasPreviewMouseDown(object o, MouseButtonEventArgs e)
    {
        CancelEdgeScroll( );
        HidePenCursor( );

        if (UseDefaultCommands)
        {
            Focus( );
        }

        // 提升为笔事件的鼠标由 CanvasPreviewStylusDown 处理
        if (e.StylusDevice != null)
        {
            return;
        }

        BeginMouseContact(e.GetPosition(this), e);
    }

    /// <summary>
    /// 鼠标按下入口：真实鼠标与设备号为 0 的笔事件共用，可写时转成合成触点
    /// </summary>
    private void BeginMouseContact(Point position, InputEventArgs e)
    {
        if (!arbiter.Accepts(InputKind.Mouse))
        {
            arbiter.Begin(InputKind.Mouse);
            e.Handled = true;
            return;
        }

        CancelLower(InputKind.Mouse);
        arbiter.Begin(InputKind.Mouse);

        if (IsReadOnly)
        {
            return;
        }

        // 触摸手势进行中或已有触摸触点等待 Raw 上报时不接受鼠标序列
        if (HasSession || touches.Count > 0 || rawOwnedNativeTouchIds.Count > 0)
        {
            e.Handled = true;
            return;
        }

        MousePointer.Down(position);
        rawBridge?.BeginMouse(position);
        e.Handled = true;
        mouseCaptured = Mouse.LeftButton == MouseButtonState.Pressed && InkHost.CaptureMouse( );

    }

    private void CanvasPreviewMouseMove(object o, MouseEventArgs e)
    {
        if (e.StylusDevice != null || !arbiter.MouseAccepted || !MousePointer.IsDown)
        {
            return;
        }

        var position = e.GetPosition(this);
        if (rawBridge is not null)
        {
            rawBridge.MouseMove(position);
        }
        else
        {
            MousePointer.Move(position);
        }

        e.Handled = true;
    }

    private void CanvasPreviewMouseUp(object o, MouseButtonEventArgs e)
    {
        if (e.StylusDevice != null)
        {
            return;
        }

        if (!MousePointer.IsDown)
        {
            arbiter.End(InputKind.Mouse);
            return;
        }

        var position = e.GetPosition(this);
        rawBridge?.FlushMouse(position);
        MousePointer.Up(position);
        arbiter.End(InputKind.Mouse);
        mouseCaptured = false;

        if (InkHost.IsMouseCaptured)
        {
            InkHost.ReleaseMouseCapture( );
        }

        e.Handled = true;
    }

    private void CanvasLostMouseCapture(object o, MouseEventArgs e)
    {
        if (!mouseCaptured || !arbiter.MouseDown)
        {
            return;
        }

        mouseCaptured = false;
        arbiter.End(InputKind.Mouse);

        rawBridge?.ResetMouse( );
        if (MousePointer.IsDown)
        {
            MousePointer.Reset( );
            ResetTouchState( );
        }
    }

    private void CanvasPreviewMouseWheel(object o, MouseWheelEventArgs e)
    {
        var command = WheelResolver.Resolve(options.WheelAction, Keyboard.Modifiers);
        CancelEdgeScroll( );

        if (command == WheelCommand.None)
        {
            return;
        }

        e.Handled = true;

        switch (command)
        {
            case WheelCommand.Zoom:
                ZoomAtCursor(e);
                break;
            case WheelCommand.Horizontal:
                ScrollBy(e.Delta, horizontal: true);
                break;
            case WheelCommand.Vertical:
                ScrollBy(e.Delta, horizontal: false);
                break;
        }
    }

    /// <summary>
    /// 按滚轮格数平移视图；高精度滚轮的小增量按比例折算
    /// </summary>
    private void ScrollBy(int delta, bool horizontal)
    {
        var view = CurrentView;
        var distance = delta / WheelDelta * ScrollStep * view.Scale;

        if (distance == 0)
        {
            return;
        }

        CurrentView = horizontal
            ? view with { OffsetX = view.OffsetX - distance }
            : view with { OffsetY = view.OffsetY - distance };
    }

    private void ZoomAtCursor(MouseWheelEventArgs e)
    {
        var view = CurrentView;
        var factor = e.Delta > 0 ? WheelZoomFactor : 1.0 / WheelZoomFactor;
        var target = Math.Clamp(view.Scale * factor, MinScale, MaxScale);
        if (Math.Abs(target / view.Scale - 1.0) < 1e-9)
        {
            return;
        }

        var cursor = e.GetPosition(this);
        var anchor = new Point(cursor.X - viewportOrigin.X, cursor.Y - viewportOrigin.Y);

        CurrentView = view.ZoomAt(anchor, target);
    }

    /// <summary>
    /// 当前图章是否有可写入对象：克隆要求有选区，粘贴要求剪贴板含墨迹
    /// </summary>
    private bool HasStampTarget(ToolSnapshot tool)
    {
        return tool.Stamp switch
        {
            StampAction.Clone => HasSelection,
            StampAction.Paste => CanPaste,
            _ => false
        };
    }

    /// <summary>
    /// 在指定位置落章，返回是否成功落章
    /// </summary>
    private bool TryStamp(ToolSnapshot tool, Point point)
    {
        if (!tool.IsStamp)
        {
            return false;
        }

        if (tool.Stamp == StampAction.Clone)
        {
            if (!HasSelection)
            {
                return false;
            }

            StampCloneAt(point);
            return true;
        }

        if (tool.Stamp == StampAction.Paste)
        {
            return StampPasteAt(point);
        }

        return false;
    }
}
