using System;

namespace InkCanvasNext;

public sealed partial record InkCanvasNextOptions
{
    /// <summary>
    /// 面积擦新触点并入已有橡皮圆时，圆边缘外允许的距离，视口 DIP
    /// </summary>
    public double EraserJoinDistance
    {
        get;
        init => field = double.IsFinite(value)
            ? Math.Clamp(value, EraserJoinDistanceMin, EraserJoinDistanceMax)
            : EraserJoinDistanceDefault;
    } = EraserJoinDistanceDefault;

    /// <summary>
    /// 面积擦并入距离默认值，视口 DIP
    /// </summary>
    public const double EraserJoinDistanceDefault = 120;

    /// <summary>
    /// 面积擦并入距离下限，视口 DIP
    /// </summary>
    public const double EraserJoinDistanceMin = 0;

    /// <summary>
    /// 面积擦并入距离上限，视口 DIP
    /// </summary>
    public const double EraserJoinDistanceMax = 400;
}
