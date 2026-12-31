using System;

namespace InkCanvasNext;

/// <summary>
/// InkCanvasNext 选项：运行期不可变；改动需重建画布。
/// 各属性在 init 时收拢到有效范围，越界值取边界
/// </summary>
public sealed partial record InkCanvasNextOptions
{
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
    /// 选区方式默认值
    /// </summary>
    public const SelectionDragMode SelectionDragModeDefault = SelectionDragMode.Lasso;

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
}
