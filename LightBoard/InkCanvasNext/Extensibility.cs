using System;
using System.Windows.Input;

namespace InkCanvasNext;

// 内层墨迹画布的可配置项

public partial class InkCanvasNext
{
    /// <summary>
    /// 获取或设置是否由宿主自行管理鼠标光标；默认 true，与 InkCanvas 的默认 false 不同
    /// </summary>
    public bool UseCustomCursor
    {
        get => InnerCanvas.UseCustomCursor;
        set => InnerCanvas.UseCustomCursor = value;
    }

    /// <summary>
    /// 获取或设置新笔画的点属性描述；默认只含 X/Y/压力，赋 null 抛异常
    /// </summary>
    public StylusPointDescription DefaultStylusPointDescription
    {
        get => InnerCanvas.DefaultStylusPointDescription;
        set => InnerCanvas.DefaultStylusPointDescription = value ?? throw new ArgumentNullException(nameof(value));
    }
}
