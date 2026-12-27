using System;

using System.Windows;

namespace InkCanvasNext;

/// <summary>
/// InkCanvasNext 选项：运行期不可变；改动需重建画布。
/// 各属性在 init 时收拢到有效范围，越界值取边界
/// </summary>
public sealed partial record InkCanvasNextOptions
{
    /// <summary>
    /// 触点数量达到此值时掌擦，取值 4 或 5
    /// </summary>
    public int PalmEraseFingers
    {
        get;
        init => field = Math.Clamp(value, PalmEraseFingersMin, PalmEraseFingersMax);
    } = PalmEraseFingersDefault;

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
    /// 上侧热区宽度，视口 DIP；0 关闭该侧提示
    /// </summary>
    public double EdgeScrollTopThreshold
    {
        get;
        init => field = ClampEdge(value);
    } = EdgeScrollTopDefault;

    /// <summary>
    /// 下侧热区宽度，视口 DIP；0 关闭该侧提示
    /// </summary>
    public double EdgeScrollBottomThreshold
    {
        get;
        init => field = ClampEdge(value);
    } = EdgeScrollBottomDefault;

    /// <summary>
    /// 左侧热区宽度，视口 DIP；0 关闭该侧提示
    /// </summary>
    public double EdgeScrollLeftThreshold
    {
        get;
        init => field = ClampEdge(value);
    } = EdgeScrollLeftDefault;

    /// <summary>
    /// 右侧热区宽度，视口 DIP；0 关闭该侧提示
    /// </summary>
    public double EdgeScrollRightThreshold
    {
        get;
        init => field = ClampEdge(value);
    } = EdgeScrollRightDefault;

    internal bool EdgeHintsEnabled => EdgeScrollTopThreshold > 0 || EdgeScrollBottomThreshold > 0
        || EdgeScrollLeftThreshold > 0 || EdgeScrollRightThreshold > 0;

    internal double EdgeThreshold(EdgeScrollSide side)
    {
        return side switch
        {
            EdgeScrollSide.Top => EdgeScrollTopThreshold,
            EdgeScrollSide.Bottom => EdgeScrollBottomThreshold,
            EdgeScrollSide.Left => EdgeScrollLeftThreshold,
            _ => EdgeScrollRightThreshold,
        };
    }

    /// <summary>
    /// 撤销历史容量；0 表示不记录历史
    /// </summary>
    public int MaxHistoryCount
    {
        get;
        init => field = Math.Clamp(value, MaxHistoryCountMin, MaxHistoryCountMax);
    } = MaxHistoryCountDefault;

    /// <summary>
    /// 鼠标滚轮行为；赋值超出枚举范围时取 Scroll
    /// </summary>
    public MouseWheelAction WheelAction
    {
        get;
        init => field = Enum.IsDefined(value) ? value : MouseWheelAction.Scroll;
    } = MouseWheelAction.Scroll;

    /// <summary>
    /// 空白处拖动创建选区的方式；赋值超出枚举范围时取 Lasso
    /// </summary>
    public SelectionDragMode SelectionDragMode
    {
        get;
        init => field = Enum.IsDefined(value) ? value : SelectionDragModeDefault;
    } = SelectionDragModeDefault;

    /// <summary>
    /// 橡皮参数
    /// </summary>
    public EraserParameters Eraser
    {
        get;
        init => field = value ?? new( );
    } = new( );

    /// <summary>
    /// 笔锋参数
    /// </summary>
    public TaperParameters Taper
    {
        get;
        init => field = value ?? new( );
    } = new( );

    /// <summary>
    /// 手写笔参数
    /// </summary>
    public PenParameters Pen
    {
        get;
        init => field = value ?? new( );
    } = new( );

    /// <summary>
    /// 激光笔轨迹中每个采样点的存活时间，秒
    /// </summary>
    public double LaserLifetime
    {
        get;
        init => field = double.IsFinite(value)
            ? Math.Clamp(value, LaserLifetimeMin, LaserLifetimeMax)
            : LaserLifetimeDefault;
    } = LaserLifetimeDefault;

    /// <summary>
    /// 掌擦触点数下限
    /// </summary>
    public const int PalmEraseFingersMin = 4;

    /// <summary>
    /// 掌擦触点数上限
    /// </summary>
    public const int PalmEraseFingersMax = 5;

    /// <summary>
    /// 掌擦触点数默认值
    /// </summary>
    public const int PalmEraseFingersDefault = PalmEraseFingersMax;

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
    /// 选区方式默认值
    /// </summary>
    public const SelectionDragMode SelectionDragModeDefault = SelectionDragMode.Lasso;

    /// <summary>
    /// 触点间距阈值相对主屏工作区宽度的派生比例
    /// </summary>
#if DEBUG
    public const double DistanceThresholdFactor = 0.9;
#else
    public const double DistanceThresholdFactor = 0.3;
#endif

    /// <summary>
    /// 边缘热区宽度下限，视口 DIP
    /// </summary>
    public const double EdgeScrollThresholdMin = 0;

    /// <summary>
    /// 边缘热区宽度上限，视口 DIP
    /// </summary>
    public const double EdgeScrollThresholdMax = 1000;

    /// <summary>
    /// 上侧热区宽度默认值，视口 DIP
    /// </summary>
    public const double EdgeScrollTopDefault = 64;

    /// <summary>
    /// 下侧热区宽度默认值，视口 DIP
    /// </summary>
    public const double EdgeScrollBottomDefault = 192;

    /// <summary>
    /// 左侧热区宽度默认值，视口 DIP
    /// </summary>
    public const double EdgeScrollLeftDefault = 64;

    /// <summary>
    /// 右侧热区宽度默认值，视口 DIP
    /// </summary>
    public const double EdgeScrollRightDefault = 96;

    /// <summary>
    /// 激光笔轨迹存活时间下限，秒
    /// </summary>
    public const double LaserLifetimeMin = 0.5;

    /// <summary>
    /// 激光笔轨迹存活时间上限，秒
    /// </summary>
    public const double LaserLifetimeMax = 10;

    /// <summary>
    /// 激光笔轨迹存活时间默认值，秒
    /// </summary>
    public const double LaserLifetimeDefault = 3;

    /// <summary>
    /// 撤销历史容量默认值
    /// </summary>
    public const int MaxHistoryCountDefault = 200;

    /// <summary>
    /// 撤销历史容量下限
    /// </summary>
    public const int MaxHistoryCountMin = 0;

    /// <summary>
    /// 撤销历史容量上限
    /// </summary>
    public const int MaxHistoryCountMax = 1000;

    private static double DefaultSpacing => DistanceThresholdFactor * SystemParameters.WorkArea.Width;

    private static double ClampGesture(double value, double min = GestureMin)
    {
        return double.IsFinite(value) ? Math.Clamp(value, min, GestureMax) : min;
    }

    private static double ClampEdge(double value)
    {
        return double.IsFinite(value) ? Math.Clamp(value, EdgeScrollThresholdMin, EdgeScrollThresholdMax) : EdgeScrollThresholdMin;
    }
}
