using System;
using System.Windows.Controls;

namespace InkCanvasNext;

// 当前生效的编辑模式与反转笔映射

public partial class InkCanvasNext
{
    /// <summary>
    /// 获取或设置反转笔是否按下；按下期间 ActiveEditingMode 取 InvertedMode，笔抬起时由输入路径复位
    /// </summary>
    public bool PenInverted
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            var before = ActiveEditingMode;
            field = value;

            if (before != ActiveEditingMode)
            {
                ActiveEditingModeChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// 获取当前生效的编辑模式；反转笔按下时取 InvertedMode，InvertedMode 为 null 时返回 null；
    /// 只读或面积擦工具时反转笔不按 InvertedMode 落墨，返回 Mode
    /// </summary>
    public InkCanvasNextMode? ActiveEditingMode
    {
        get
        {
            if (!PenInverted || IsReadOnly || DrawingAttributes.Mode == InkCanvasNextMode.EraseArea)
            {
                return DrawingAttributes.Mode;
            }

            return DrawingAttributes.InvertedMode;
        }
    }

    /// <summary>
    /// 当前生效的编辑模式变化时触发
    /// </summary>
    public event EventHandler? ActiveEditingModeChanged;

    private InkCanvasEditingMode ResolveInvertedEditingMode( )
    {
        if (IsReadOnly || DrawingAttributes.Mode == InkCanvasNextMode.EraseArea)
        {
            return InkCanvasEditingMode.None;
        }

        return DrawingAttributes.InvertedMode switch
        {
            null => InkCanvasEditingMode.None,
            InkCanvasNextMode.Ink => InkCanvasEditingMode.Ink,
            InkCanvasNextMode.EraseStroke => InkCanvasEditingMode.EraseByStroke,
            _ => InkCanvasEditingMode.None
        };
    }
}
