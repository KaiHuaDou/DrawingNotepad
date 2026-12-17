using System.Collections.Generic;
using System.Windows;
using System.Windows.Ink;

namespace InkCanvasNext;

// 选区属性改写：一次点选把多笔的旧属性与新属性并成一步撤销
internal sealed class AttributeChanges(
    IReadOnlyList<(Stroke Stroke, DrawingAttributes Before, DrawingAttributes After)> items) : IHistoryChange
{
    void IHistoryChange.Apply(InkCanvasNext owner)
    {
        foreach (var (stroke, _, after) in items)
        {
            stroke.DrawingAttributes = after;
        }
    }

    void IHistoryChange.Revert(InkCanvasNext owner)
    {
        foreach (var (stroke, before, _) in items)
        {
            stroke.DrawingAttributes = before;
        }
    }

    void IHistoryChange.Translate(Vector shift)
    {
    }
}
