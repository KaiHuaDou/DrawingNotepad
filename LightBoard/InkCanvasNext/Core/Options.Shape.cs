namespace InkCanvasNext;

/// <summary>
/// 形状绘制选项
/// </summary>
public sealed partial record InkCanvasNextOptions
{
    /// <summary>
    /// 是否在椭圆与双曲线上绘制焦点标记
    /// </summary>
    public bool ShapeDrawFocus
    {
        get;
        init;
    } = ShapeDrawFocusDefault;

    /// <summary>
    /// 绘制圆锥曲线焦点的默认值
    /// </summary>
    public const bool ShapeDrawFocusDefault = true;
}
