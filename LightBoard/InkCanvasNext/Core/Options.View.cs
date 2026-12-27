namespace InkCanvasNext;

/// <summary>
/// 视口变换选项
/// </summary>
public sealed partial record InkCanvasNextOptions
{
    /// <summary>
    /// 是否允许手势变换视口；关闭后多指各自执行当前工具
    /// </summary>
    public bool ViewTransformEnabled
    {
        get;
        init;
    } = ViewTransformEnabledDefault;

    /// <summary>
    /// 手势变换视口的默认开关
    /// </summary>
    public const bool ViewTransformEnabledDefault = true;
}
