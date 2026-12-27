using System.Windows;
using System.Windows.Input;

namespace InkCanvasNext;

/// <summary>
/// 鼠标或手写笔的合成触点设备：把指针操作上报为触摸序列
/// 位置以控件坐标系存储，GetTouchPoint 按布局变换与滚动平移换算到目标元素
/// </summary>
internal sealed class SyntheticTouchDevice(InkCanvasNext owner, int id) : TouchDevice(id)
{
    internal const int MouseId = int.MaxValue - 1;
    internal const int PenId = int.MaxValue - 2;

    private bool active;

    internal Point Position { get; private set; }

    internal float Pressure { get; private set; } = InkCanvasNext.DefaultPressure;

    internal bool HasPressure { get; private set; }

    internal bool IsDown { get; private set; }

    public override TouchPoint GetTouchPoint(IInputElement? relativeTo)
    {
        var position = relativeTo is UIElement element ? owner.TranslatePoint(Position, element) : Position;

        // 1×1 尺寸落在手掌通道的有效范围之外：合成触点始终按手指处理
        return new TouchPoint(this, position, new Rect(position, new Size(1, 1)), IsDown ? TouchAction.Move : TouchAction.Up);
    }

    public override TouchPointCollection GetIntermediateTouchPoints(IInputElement? relativeTo)
    {
        return [];
    }

    internal void Down(Point rootPosition)
    {
        Down(rootPosition, InkCanvasNext.DefaultPressure, false);
    }

    internal void Down(Point rootPosition, float pressure, bool hasPressure)
    {
        if (IsDown)
        {
            Reset( );
        }

        if (!active)
        {
            SetActiveSource(PresentationSource.FromVisual(owner));
            Activate( );
            active = true;
        }

        Pressure = pressure;
        HasPressure = hasPressure;
        Position = rootPosition;
        IsDown = true;
        Capture(owner.InnerCanvas);
        ReportDown( );
    }

    internal void Move(Point rootPosition)
    {
        Move(rootPosition, Pressure, HasPressure);
    }

    internal void Move(Point rootPosition, float pressure, bool hasPressure)
    {
        if (!IsDown)
        {
            return;
        }

        Pressure = pressure;
        HasPressure = hasPressure;
        Position = rootPosition;
        ReportMove( );
    }

    /// <summary>
    /// 按手写笔报文里的全部采样点依次更新合成触点
    /// </summary>
    internal void MoveFrom(StylusEventArgs e)
    {
        var points = e.GetStylusPoints(owner.InnerCanvas);
        if (points.Count == 0)
        {
            Move(e.GetPosition(owner));
            return;
        }

        var usesDevicePressure = owner.UsesDevicePressure(e.StylusDevice);
        foreach (var point in points)
        {
            Move(
                owner.InnerCanvas.TranslatePoint(new Point(point.X, point.Y), owner),
                usesDevicePressure ? owner.MapPenPressure(point.PressureFactor) : InkCanvasNext.DefaultPressure,
                usesDevicePressure);
        }
    }

    internal void Up(Point rootPosition)
    {
        if (!IsDown)
        {
            return;
        }

        Position = rootPosition;
        IsDown = false;
        ReportUp( );
        Release( );
    }

    /// <summary>
    /// 清掉没有收到抬起事件的序列（窗口失活、捕获被抢走），下次按下才能重新开始
    /// </summary>
    internal void Reset( )
    {
        IsDown = false;
        Pressure = InkCanvasNext.DefaultPressure;
        Release( );
    }

    private void Release( )
    {
        if (!active)
        {
            return;
        }

        active = false;
        Deactivate( );
    }
}
