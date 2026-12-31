using System;
using System.Windows.Input;

namespace InkCanvasNext;

// 新笔画的点集描述配置

public partial class InkCanvasNext
{
    /// <summary>
    /// 获取或设置新笔画的点属性描述；默认只含 X/Y/压力，赋 null 抛异常
    /// </summary>
    public StylusPointDescription DefaultStylusPointDescription
    {
        get;
        set => field = value ?? throw new ArgumentNullException(nameof(value));
    } = new( );
}
