using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace InkCanvasNext;

// 手写笔输入路径：可写时经 PenPointer 进入触摸状态机，反转笔仅在映射到面积擦时进入
public partial class InkCanvasNext
{
    private readonly InputArbiter arbiter = new( );

    private bool penInRange;
    private bool penCaptured;

    internal SyntheticTouchDevice PenPointer { get; private set; } = null!;

    private void CanvasPreviewStylusDown(object o, StylusDownEventArgs e)
    {
        HidePenCursor( );

        if (e.StylusDevice is not { } device)
        {
            return;
        }

        var kind = InputArbiter.KindOf(device);

        if (kind == InputKind.Touch)
        {
            if (arbiter.TouchCount == 0)
            {
                CancelLower(InputKind.Touch);
            }

            return;
        }

        if (kind == InputKind.Mouse)
        {
            BeginMouseContact(e.GetPosition(this), e);
            return;
        }

        if (!arbiter.Accepts(InputKind.Stylus))
        {
            arbiter.Begin(InputKind.Stylus);
            e.Handled = true;
            return;
        }

        if (touches.Count > 0)
        {
            ResetTouchState( );
        }

        arbiter.Begin(InputKind.Stylus);
        var usesDevicePressure = UsesDevicePressure(device);
        e.Handled = BeginPenContact(
            e.Inverted,
            e.GetPosition(this),
            ReadPenPressure(e, usesDevicePressure),
            usesDevicePressure);
    }

    private bool BeginPenContact(bool inverted, Point position, float pressure, bool usesDevicePressure)
    {
        PenInverted = inverted;

        if (IsBarrelErasing( ))
        {
            return false;
        }

        if (UsesPenTouch(inverted))
        {
            InnerCanvas.CaptureStylus( );
            penCaptured = InnerCanvas.IsStylusCaptured;
            PenPointer.Down(position, pressure, usesDevicePressure);
            return true;
        }

        return false;
    }

    private float ReadPenPressure(StylusEventArgs e, bool usesDevicePressure)
    {
        if (!usesDevicePressure)
        {
            return DefaultPressure;
        }

        var points = e.GetStylusPoints(InnerCanvas);
        return points.Count > 0
            ? MapPenPressure(points[^1].PressureFactor)
            : DefaultPressure;
    }

    /// <summary>
    /// 手写笔设备是否提供可用压力：平板支持压力且设置开启设备压力
    /// </summary>
    internal bool UsesDevicePressure(StylusDevice? device)
    {
        return device is not null
            && options.Pen.UseDevicePressure
            && device.TabletDevice.TabletHardwareCapabilities.HasFlag(TabletHardwareCapabilities.SupportsPressure);
    }

    /// <summary>
    /// 手写笔设备压力换算成写入采样点的 WPF 压力；关闭设备压力时固定为默认值
    /// </summary>
    internal float MapPenPressure(float pressure)
    {
        return DevicePressure.Map(pressure, options.Pen.UseDevicePressure);
    }

    internal bool UsesPenTouch(bool inverted)
    {
        if (IsReadOnly)
        {
            return false;
        }

        if (Snapshot.IsLaser || Snapshot.IsAreaErase)
        {
            return true;
        }

        if (inverted)
        {
            return DrawingAttributes.InvertedMode == InkCanvasNextMode.EraseArea;
        }

        return true;
    }

    private void CanvasPreviewStylusMove(object o, StylusEventArgs e)
    {
        if (e.StylusDevice is not { } device)
        {
            return;
        }

        var kind = InputArbiter.KindOf(device);

        if (kind == InputKind.Touch)
        {
            HidePenCursor( );
            return;
        }

        if (kind == InputKind.Mouse)
        {
            HidePenCursor( );

            if (!arbiter.MouseAccepted)
            {
                if (arbiter.MouseDown)
                {
                    e.Handled = true;
                }

                return;
            }

            if (MousePointer.IsDown)
            {
                MousePointer.MoveFrom(e);
                e.Handled = true;
            }

            return;
        }

        if (!arbiter.PenAccepted)
        {
            if (arbiter.PenDown)
            {
                e.Handled = true;
            }

            return;
        }

        if (PenPointer.IsDown)
        {
            PenPointer.MoveFrom(e);
            e.Handled = true;
            return;
        }

        if (penInRange && e.InAir)
        {
            UpdatePenCursor(e.GetPosition(this));
        }
    }

    private void CanvasPreviewStylusUp(object o, StylusEventArgs e)
    {
        HidePenCursor( );

        if (e.StylusDevice is not { } device)
        {
            return;
        }

        var kind = InputArbiter.KindOf(device);

        if (kind == InputKind.Touch)
        {
            return;
        }

        if (kind == InputKind.Mouse)
        {
            var accepted = arbiter.MouseAccepted;

            if (MousePointer.IsDown)
            {
                MousePointer.Up(e.GetPosition(this));
                e.Handled = true;
            }

            arbiter.End(InputKind.Mouse);

            if (!accepted)
            {
                e.Handled = true;
            }

            return;
        }

        var penAccepted = arbiter.PenAccepted;
        var synthetic = PenPointer.IsDown;

        if (synthetic)
        {
            PenPointer.Up(e.GetPosition(this));
            e.Handled = true;
        }

        arbiter.End(InputKind.Stylus);
        EndPenContact( );
        ReleasePenCapture( );

        if (!penAccepted)
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// 释放笔自行取得的 Stylus 捕获；WPF 原生命中不得由这里释放
    /// </summary>
    private void ReleasePenCapture( )
    {
        if (!penCaptured)
        {
            return;
        }

        penCaptured = false;

        if (InnerCanvas.IsStylusCaptured)
        {
            InnerCanvas.ReleaseStylusCapture( );
        }
    }

    /// <summary>
    /// 合成触点序列结束：同步结束对应输入的仲裁状态，避免窗口失活后残留按下
    /// </summary>
    private void EndPointerContact(SyntheticTouchDevice pointer)
    {
        if (ReferenceEquals(pointer, MousePointer))
        {
            arbiter.End(InputKind.Mouse);
            return;
        }

        if (ReferenceEquals(pointer, PenPointer))
        {
            arbiter.End(InputKind.Stylus);
            EndPenContact( );
        }
    }

    private void CanvasPreviewStylusInRange(object o, StylusEventArgs e)
    {
        if (e.StylusDevice is not { } device || InputArbiter.KindOf(device) != InputKind.Stylus)
        {
            return;
        }

        penInRange = true;
    }

    private void CanvasPreviewStylusOutOfRange(object o, StylusEventArgs e)
    {
        if (e.StylusDevice is not { } device || InputArbiter.KindOf(device) != InputKind.Stylus)
        {
            return;
        }

        penInRange = false;
        barrelPressed = false;
        HidePenCursor( );

        if (arbiter.PenDown)
        {
            ResetTouchState( );
        }
    }

    private void CanvasPreviewStylusInAirMove(object o, StylusEventArgs e)
    {
        if (e.StylusDevice is not { } device || InputArbiter.KindOf(device) != InputKind.Stylus)
        {
            return;
        }

        if (penInRange && !arbiter.PenDown)
        {
            UpdatePenCursor(e.GetPosition(this));
        }
    }

    private void CanvasLostStylusCapture(object o, StylusEventArgs e)
    {
        penCaptured = false;
        HidePenCursor( );

        if (arbiter.MouseDown || MousePointer.IsDown)
        {
            if (MousePointer.IsDown)
            {
                MousePointer.Reset( );
            }

            ResetTouchState( );
            return;
        }

        if (arbiter.PenDown || PenPointer.IsDown)
        {
            ResetTouchState( );
        }
    }

    private void CancelLower(InputKind accepted)
    {
        if (accepted == InputKind.Touch && (arbiter.MouseDown || arbiter.PenDown))
        {
            ResetTouchState( );
            return;
        }

        if (accepted == InputKind.Mouse && arbiter.PenDown)
        {
            ResetTouchState( );
        }
    }
}
