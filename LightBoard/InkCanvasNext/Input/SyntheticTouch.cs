using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;

namespace InkCanvasNext;

/// <summary>
/// 鼠标、手写笔或 Raw Input 触摸的合成触点设备：把指针操作上报为触摸序列
/// 位置以控件坐标系存储，GetTouchPoint 按布局变换与滚动平移换算到目标元素
/// </summary>
internal sealed class SyntheticTouchDevice(InkCanvasNext owner, int id) : TouchDevice(id)
{
    internal const int MouseId = int.MaxValue - 1;
    internal const int PenId = int.MaxValue - 2;

    private readonly List<(Point Position, float Pressure)> batch = [];

    private bool active;

    internal Point Position { get; private set; }

    internal float Pressure { get; private set; } = InkCanvasNext.DefaultPressure;

    internal bool HasPressure { get; private set; }

    internal bool IsDown { get; private set; }

    /// <summary>
    /// 真实触摸通道的合成触点，参与手掌分类与触摸仲裁
    /// </summary>
    internal bool IsTouch { get; init; }

    internal Size ContactSize { get; set; } = new(1, 1);

    public override TouchPoint GetTouchPoint(IInputElement? relativeTo)
    {
        var position = relativeTo is UIElement element ? owner.TranslatePoint(Position, element) : Position;

        // 1×1 尺寸落在手掌通道的有效范围之外：鼠标与手写笔合成触点始终按手指处理
        return new TouchPoint(this, position, new Rect(position, ContactSize), IsDown ? TouchAction.Move : TouchAction.Up);
    }

    public override TouchPointCollection GetIntermediateTouchPoints(IInputElement? relativeTo)
    {
        var result = new TouchPointCollection( );
        if (batch.Count <= 1)
        {
            return result;
        }

        var transform = relativeTo is UIElement element ? owner.TransformToVisual(element) : null;
        foreach (var (position, _) in batch)
        {
            var point = transform is not null ? transform.Transform(position) : position;
            result.Add(new TouchPoint(this, point, new Rect(point, ContactSize), TouchAction.Move));
        }

        return result;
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

        batch.Clear( );
        Pressure = pressure;
        HasPressure = hasPressure;
        Position = rootPosition;
        IsDown = true;
        Capture(owner.InkHost);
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

        batch.Clear( );
        Pressure = pressure;
        HasPressure = hasPressure;
        Position = rootPosition;
        ReportMove( );
    }

    /// <summary>
    /// 一次报文携带多个采样点时只上报一次触摸移动，批点由 GetIntermediateTouchPoints 暴露
    /// </summary>
    internal void MoveBatch(IReadOnlyList<(Point Position, float Pressure)> points, bool hasPressure)
    {
        if (!IsDown || points.Count == 0)
        {
            return;
        }

        batch.Clear( );
        batch.AddRange(points);

        var last = batch[^1];
        Pressure = last.Pressure;
        HasPressure = hasPressure;
        Position = last.Position;
        ReportMove( );
    }

    /// <summary>
    /// 按手写笔报文里的全部采样点依次更新合成触点
    /// </summary>
    internal void MoveFrom(StylusEventArgs e)
    {
        var points = e.GetStylusPoints(owner.InkHost);
        if (points.Count == 0)
        {
            Move(e.GetPosition(owner));
            return;
        }

        var usesDevicePressure = owner.UsesDevicePressure(e.StylusDevice);
        foreach (var point in points)
        {
            Move(
                owner.InkHost.TranslatePoint(new Point(point.X, point.Y), owner),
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

        batch.Clear( );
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
        batch.Clear( );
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
