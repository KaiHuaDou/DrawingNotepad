using System.Windows;
using System.Windows.Ink;

namespace InkCanvasNext;

// 选区查询与编程接口

public partial class InkCanvasNext
{
    /// <summary>
    /// 获取选区包围盒，内容坐标；无选区时为 Rect.Empty
    /// </summary>
    public Rect SelectionBounds => selection.Bounds;

    /// <summary>
    /// 选中指定笔画并切到选择模式；null 或空集合清空选区
    /// </summary>
    public void Select(StrokeCollection? strokes)
    {
        if (IsReadOnly)
        {
            return;
        }

        if (DrawingAttributes.Mode != InkCanvasNextMode.Select)
        {
            DrawingAttributes = DrawingAttributes with { Mode = InkCanvasNextMode.Select, Stamp = StampAction.None };
        }

        selection.SetStrokes(strokes ?? []);
    }
}
