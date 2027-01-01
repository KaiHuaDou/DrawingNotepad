using System;
using System.Windows;

namespace InkCanvasNext;

/// <summary>
/// 触摸与手势选项
/// </summary>
public sealed partial record InkCanvasNextOptions
{
    /// <summary>
    /// 单指起笔位移阈值，视口 DIP
    /// </summary>
    public double TouchDisplacementThreshold
    {
        get;
        init
        {
            field = ClampGesture(value);
            TouchDisplacementThreshold2 = field * field;
        }
    } = TouchDisplacementThresholdDefault;

    /// <summary>
    /// <see cref="TouchDisplacementThreshold"/> 的平方，逐事件判定的热点路径预计算
    /// </summary>
    internal double TouchDisplacementThreshold2
    {
        get;
        private init;
    } = TouchDisplacementThresholdDefault * TouchDisplacementThresholdDefault;

    /// <summary>
    /// 双指平移锁定阈值，视口 DIP
    /// </summary>
    public double PanZoomDisplaceThreshold
    {
        get;
        init
        {
            field = ClampGesture(value);
            PanZoomDisplaceThreshold2 = field * field;
        }
    } = PanZoomDisplaceThresholdDefault;

    /// <summary>
    /// <see cref="PanZoomDisplaceThreshold"/> 的平方，逐事件判定的热点路径预计算
    /// </summary>
    internal double PanZoomDisplaceThreshold2
    {
        get;
        private init;
    } = PanZoomDisplaceThresholdDefault * PanZoomDisplaceThresholdDefault;

    /// <summary>
    /// 多指近乎同时落下的时间窗口，毫秒；0 关闭同时落指判定
    /// </summary>
    public int SimultaneousTouchWindow
    {
        get;
        init => field = Math.Clamp(value, SimultaneousTouchWindowMin, SimultaneousTouchWindowMax);
    } = SimultaneousTouchWindowDefault;

    /// <summary>
    /// 多指同时落指允许的触点位移，视口 DIP
    /// </summary>
    public double SimultaneousTouchMoveTolerance
    {
        get;
        init
        {
            field = ClampGesture(value, SimultaneousTouchMoveToleranceMin);
            SimultaneousTouchMoveTolerance2 = field * field;
        }
    } = SimultaneousTouchMoveToleranceDefault;

    /// <summary>
    /// <see cref="SimultaneousTouchMoveTolerance"/> 的平方，逐事件判定的热点路径预计算
    /// </summary>
    internal double SimultaneousTouchMoveTolerance2
    {
        get;
        private init;
    } = SimultaneousTouchMoveToleranceDefault * SimultaneousTouchMoveToleranceDefault;

    /// <summary>
    /// 多指近乎同时落下时的位置分组距离，视口 DIP；赋非正值或非有限值时按主屏工作区宽度派生
    /// </summary>
    public double SimultaneousTouchGroupDistance
    {
        get;
        init
        {
            field = double.IsFinite(value) && value > 0 ? value : DefaultSpacing;
            SimultaneousTouchGroupDistance2 = field * field;
        }
    } = DefaultSpacing;

    /// <summary>
    /// <see cref="SimultaneousTouchGroupDistance"/> 的平方，逐事件判定的热点路径预计算
    /// </summary>
    internal double SimultaneousTouchGroupDistance2
    {
        get;
        private init;
    } = DefaultSpacing * DefaultSpacing;

    /// <summary>
    /// 落指批次内忽略位置的前若干指上限；取值 1 到 3，1 表示不按位置合并
    /// </summary>
    public int SimultaneousTouchGroupIgnorePositionMaxFingers
    {
        get;
        init => field = Math.Clamp(value, SimultaneousTouchGroupIgnorePositionMaxFingersMin, SimultaneousTouchGroupIgnorePositionMaxFingersMax);
    } = SimultaneousTouchGroupIgnorePositionMaxFingersDefault;

    /// <summary>
    /// 多指同时落指时间窗口默认值，毫秒
    /// </summary>
    public const int SimultaneousTouchWindowDefault = 100;

    /// <summary>
    /// 多指同时落指时间窗口下限，毫秒
    /// </summary>
    public const int SimultaneousTouchWindowMin = 0;

    /// <summary>
    /// 多指同时落指时间窗口上限，毫秒
    /// </summary>
    public const int SimultaneousTouchWindowMax = 500;

    /// <summary>
    /// 多指同时落指容许位移默认值，视口 DIP
    /// </summary>
    public const double SimultaneousTouchMoveToleranceDefault = 12;

    /// <summary>
    /// 多指同时落指容许位移下限，视口 DIP
    /// </summary>
    public const double SimultaneousTouchMoveToleranceMin = 0;

    /// <summary>
    /// 落指批次忽略位置的手指数上限默认值
    /// </summary>
    public const int SimultaneousTouchGroupIgnorePositionMaxFingersDefault = 3;

    /// <summary>
    /// 落指批次忽略位置的手指数上限下限
    /// </summary>
    public const int SimultaneousTouchGroupIgnorePositionMaxFingersMin = 1;

    /// <summary>
    /// 落指批次忽略位置的手指数上限上限
    /// </summary>
    public const int SimultaneousTouchGroupIgnorePositionMaxFingersMax = 3;

    /// <summary>
    /// 双指捏合锁定间距，视口 DIP
    /// </summary>
    public double PinchLockDistance
    {
        get;
        init
        {
            field = ClampGesture(value);
            PinchLockDistance2 = field * field;
        }
    } = PinchLockDistanceDefault;

    /// <summary>
    /// 双指缩放是否启用软死区；关闭后按指距比例线性缩放
    /// </summary>
    public bool SmoothZoom
    {
        get;
        init;
    } = SmoothZoomDefault;

    /// <summary>
    /// 双指缩放的最大乘性滞后；取值收进 [0.01, 0.5]，非有限值取默认值
    /// </summary>
    public double SmoothLag
    {
        get;
        init => field = double.IsFinite(value)
            ? Math.Clamp(value, SmoothLagMin, SmoothLagMax)
            : SmoothLagDefault;
    } = SmoothLagDefault;

    /// <summary>
    /// 多指书写是否只允许从单指绘制迁入
    /// </summary>
    public bool MultiDrawFromDrawOnly
    {
        get;
        init;
    } = MultiDrawFromDrawOnlyDefault;

    /// <summary>
    /// <see cref="PinchLockDistance"/> 的平方，逐事件判定的热点路径预计算
    /// </summary>
    internal double PinchLockDistance2
    {
        get;
        private init;
    } = PinchLockDistanceDefault * PinchLockDistanceDefault;

    /// <summary>
    /// 触点间距阈值，视口 DIP；赋非正值或非有限值时按主屏工作区宽度派生
    /// </summary>
    public double TouchSpacingThreshold
    {
        get;
        init
        {
            field = double.IsFinite(value) && value > 0 ? value : DefaultSpacing;
            TouchSpacingThreshold2 = field * field;
        }
    } = DefaultSpacing;

    /// <summary>
    /// <see cref="TouchSpacingThreshold"/> 的平方，逐事件判定的热点路径预计算
    /// </summary>
    internal double TouchSpacingThreshold2
    {
        get;
        private init;
    } = DefaultSpacing * DefaultSpacing;

    /// <summary>
    /// 手势类阈值下限，视口 DIP
    /// </summary>
    public const double GestureMin = 1;

    /// <summary>
    /// 手势类阈值上限，视口 DIP
    /// </summary>
    public const double GestureMax = 200;

    /// <summary>
    /// 单指起笔位移阈值默认值，视口 DIP
    /// </summary>
    public const double TouchDisplacementThresholdDefault = 20;

    /// <summary>
    /// 双指平移锁定阈值默认值，视口 DIP
    /// </summary>
    public const double PanZoomDisplaceThresholdDefault = 36;

    /// <summary>
    /// 双指捏合锁定间距默认值，视口 DIP
    /// </summary>
    public const double PinchLockDistanceDefault = 16;

    /// <summary>
    /// 双指缩放平滑曲线开关默认值
    /// </summary>
    public const bool SmoothZoomDefault = true;

    /// <summary>
    /// 双指缩放最大乘性滞后下限
    /// </summary>
    public const double SmoothLagMin = 0.01;

    /// <summary>
    /// 双指缩放最大乘性滞后上限
    /// </summary>
    public const double SmoothLagMax = 0.5;

    /// <summary>
    /// 双指缩放最大乘性滞后默认值
    /// </summary>
    public const double SmoothLagDefault = 0.05;

    /// <summary>
    /// 多指书写只从单指绘制迁入的默认值
    /// </summary>
    public const bool MultiDrawFromDrawOnlyDefault = true;

    /// <summary>
    /// 触点间距阈值相对主屏工作区宽度的派生比例
    /// </summary>
#if DEBUG
    public const double DistanceThresholdFactor = 0.9;
#else
    public const double DistanceThresholdFactor = 0.3;
#endif

    private static double DefaultSpacing => DistanceThresholdFactor * SystemParameters.WorkArea.Width;

    private static double ClampGesture(double value, double min = GestureMin)
    {
        return double.IsFinite(value) ? Math.Clamp(value, min, GestureMax) : min;
    }
}
