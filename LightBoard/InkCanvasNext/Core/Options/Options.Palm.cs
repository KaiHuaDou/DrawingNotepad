using System;
using System.Windows;

namespace InkCanvasNext;

/// <summary>
/// 手掌面积参数：阈值默认 150 × 100 视口 DIP，判据为长短边的严格大于。
/// 本文件只放「触点分类」参数；手掌擦除的直径与调整窗口属于橡皮行为，见 <see cref="EraserParameters"/>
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
    /// 手掌触点长边阈值，视口 DIP；构造时保证不小于 <see cref="PalmMinHeight"/>
    /// </summary>
    public double PalmMinWidth
    {
        get;
        init => field = ClampPalm(Math.Max(value, PalmMinHeight), PalmMinWidthMin, PalmMinWidthMax, PalmMinWidthDefault);
    } = PalmMinWidthDefault;

    /// <summary>
    /// 手掌触点短边阈值，视口 DIP；构造时保证不大于 <see cref="PalmMinWidth"/>
    /// </summary>
    public double PalmMinHeight
    {
        get;
        init => field = ClampPalm(Math.Min(value, PalmMinWidth), PalmMinHeightMin, PalmMinHeightMax, PalmMinHeightDefault);
    } = PalmMinHeightDefault;

    /// <summary>
    /// 手掌碎片与已有手掌的聚类距离，视口 DIP
    /// </summary>
    public double PalmClusterDistance
    {
        get;
        init
        {
            field = ClampPalm(value, PalmClusterDistanceMin, PalmClusterDistanceMax, PalmClusterDistanceDefault);
            PalmClusterDistance2 = field * field;
        }
    } = PalmClusterDistanceDefault;

    /// <summary>
    /// <see cref="PalmClusterDistance"/> 的平方，逐事件判定的热点路径预计算
    /// </summary>
    internal double PalmClusterDistance2
    {
        get;
        private init;
    } = PalmClusterDistanceDefault * PalmClusterDistanceDefault;

    /// <summary>
    /// 多个手掌碎片的面积和阈值，等于长短边阈值之积
    /// </summary>
    internal double PalmClusterMinArea => PalmMinWidth * PalmMinHeight;

    /// <summary>
    /// 手掌长边阈值默认值，视口 DIP
    /// </summary>
    public const double PalmMinWidthDefault = 150;

    /// <summary>
    /// 手掌长边阈值下限，视口 DIP
    /// </summary>
    public const double PalmMinWidthMin = 100;

    /// <summary>
    /// 手掌长边阈值上限，视口 DIP
    /// </summary>
    public const double PalmMinWidthMax = 400;

    /// <summary>
    /// 手掌短边阈值默认值，视口 DIP
    /// </summary>
    public const double PalmMinHeightDefault = 100;

    /// <summary>
    /// 手掌短边阈值下限，视口 DIP
    /// </summary>
    public const double PalmMinHeightMin = 60;

    /// <summary>
    /// 手掌短边阈值上限，视口 DIP
    /// </summary>
    public const double PalmMinHeightMax = 300;

    /// <summary>
    /// 手掌碎片聚类距离默认值，视口 DIP
    /// </summary>
    public const double PalmClusterDistanceDefault = 120;

    /// <summary>
    /// 手掌碎片聚类距离下限，视口 DIP
    /// </summary>
    public const double PalmClusterDistanceMin = 60;

    /// <summary>
    /// 手掌碎片聚类距离上限，视口 DIP
    /// </summary>
    public const double PalmClusterDistanceMax = 200;

    /// <summary>
    /// 手掌判据按长短边归一化，两个方向都严格大于阈值
    /// </summary>
    internal bool IsPalmSize(Size size)
    {
        return Math.Max(size.Width, size.Height) > PalmMinWidth
            && Math.Min(size.Width, size.Height) > PalmMinHeight;
    }

    private static double ClampPalm(double value, double min, double max, double fallback)
    {
        return double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
    }
}
