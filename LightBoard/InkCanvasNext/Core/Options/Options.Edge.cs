using System;

namespace InkCanvasNext;

/// <summary>
/// 边缘提示选项
/// </summary>
public sealed partial record InkCanvasNextOptions
{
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

    private static double ClampEdge(double value)
    {
        return double.IsFinite(value) ? Math.Clamp(value, EdgeScrollThresholdMin, EdgeScrollThresholdMax) : EdgeScrollThresholdMin;
    }
}
