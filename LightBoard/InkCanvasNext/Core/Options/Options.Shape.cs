using System.Windows;

namespace InkCanvasNext;
/// <summary>
/// 形状绘制选项
/// </summary>
public sealed partial record InkCanvasNextOptions
{
    /// <summary>
    /// 直线与射线绘制的总长度，单位为视口 DIP；赋非正值或非有限值时取默认值
    /// </summary>
    public double LineScreenLength
    {
        get; init => field = double.IsFinite(value) && value > 0 ? value : DefaultLineScreenLength;
    } = DefaultLineScreenLength;

    /// <summary>
    /// 是否在圆锥曲线上绘制焦点标记
    /// </summary>
    public bool ShapeDrawFocus
    {
        get;
        init;
    } = ShapeDrawFocusDefault;

    /// <summary>
    /// 是否在圆上绘制圆心标记
    /// </summary>
    public bool ShapeDrawCenter
    {
        get;
        init;
    } = ShapeDrawCenterDefault;

    /// <summary>
    /// 是否绘制双曲线渐近线
    /// </summary>
    public bool ShapeDrawAsymptote
    {
        get;
        init;
    } = ShapeDrawAsymptoteDefault;

    /// <summary>
    /// 是否绘制圆柱底面圆心标记
    /// </summary>
    public bool ShapeDrawCylinderBaseCenter
    {
        get;
        init;
    } = ShapeDrawCylinderBaseCenterDefault;

    /// <summary>
    /// 是否绘制圆锥底面圆心标记
    /// </summary>
    public bool ShapeDrawConeBaseCenter
    {
        get;
        init;
    } = ShapeDrawConeBaseCenterDefault;

    /// <summary>
    /// 是否以虚线绘制圆柱的隐藏轮廓
    /// </summary>
    public bool ShapeCylinderDashed
    {
        get;
        init;
    } = ShapeCylinderDashedDefault;

    /// <summary>
    /// 是否以虚线绘制圆锥的隐藏轮廓
    /// </summary>
    public bool ShapeConeDashed
    {
        get;
        init;
    } = ShapeConeDashedDefault;

    /// <summary>
    /// 是否以虚线绘制正方体的隐藏棱
    /// </summary>
    public bool ShapeCubeDashed
    {
        get;
        init;
    } = ShapeCubeDashedDefault;

    /// <summary>
    /// 绘制圆锥曲线焦点的默认值
    /// </summary>
    public const bool ShapeDrawFocusDefault = true;

    /// <summary>
    /// 绘制圆心标记的默认值
    /// </summary>
    public const bool ShapeDrawCenterDefault = true;

    /// <summary>
    /// 绘制双曲线渐近线的默认值
    /// </summary>
    public const bool ShapeDrawAsymptoteDefault = true;

    /// <summary>
    /// 绘制圆柱底面圆心标记的默认值
    /// </summary>
    public const bool ShapeDrawCylinderBaseCenterDefault = true;

    /// <summary>
    /// 绘制圆锥底面圆心标记的默认值
    /// </summary>
    public const bool ShapeDrawConeBaseCenterDefault = true;

    /// <summary>
    /// 圆柱隐藏轮廓虚线的默认值
    /// </summary>
    public const bool ShapeCylinderDashedDefault = true;

    /// <summary>
    /// 圆锥隐藏轮廓虚线的默认值
    /// </summary>
    public const bool ShapeConeDashedDefault = true;

    /// <summary>
    /// 正方体隐藏棱虚线的默认值
    /// </summary>
    public const bool ShapeCubeDashedDefault = true;

    private static double DefaultLineScreenLength => SystemParameters.WorkArea.Width;
}
