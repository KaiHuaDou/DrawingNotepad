using System;
using System.Windows;
using System.Windows.Input;

namespace InkCanvasNext;

internal enum TouchKind
{
    Finger,
    Palm
}

/// <summary>
/// 触点：位置取根可视坐标，尺寸取 TouchPoint.Size（视口 DIP）；
/// Kind 由尺寸通道在按下时分类，无法上报有效尺寸的设备始终为 Finger；
/// DownPosition、DownTick 与 MaxMove2 记录按下位置、按下时刻与最大位移平方
/// </summary>
internal readonly record struct TouchContact(
    TouchDevice Device,
    Point Position,
    Size Size,
    TouchKind Kind,
    Point DownPosition,
    long DownTick,
    double MaxMove2,
    bool JoinedAreaEraser = false,
    bool InLandingBatch = false)
{
    private const double UsableSizeMin = 20;
    private const double UsableSizeMax = 2000;

    internal bool IsPalm => Kind == TouchKind.Palm;

    /// <summary>
    /// 触点坐标换算到指定画布的内容坐标
    /// </summary>
    internal Point CanvasPoint(UIElement canvas)
    {
        return Device.GetTouchPoint(canvas).Position;
    }

    /// <summary>
    /// 触点尺寸是否落在有效范围：过小视为噪声，过大视为单位异常
    /// </summary>
    internal static bool IsUsableSize(Size size)
    {
        return size.Width >= UsableSizeMin
            && size.Width <= UsableSizeMax
            && size.Height >= UsableSizeMin
            && size.Height <= UsableSizeMax;
    }
}
