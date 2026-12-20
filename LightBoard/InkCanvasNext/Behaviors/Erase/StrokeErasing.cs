using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Ink;

namespace InkCanvasNext;

/// <summary>
/// 删除笔画前的载荷
/// </summary>
public sealed class StrokeErasingEventArgs(Stroke stroke) : CancelEventArgs
{
    /// <summary>
    /// 即将删除的笔画
    /// </summary>
    public Stroke Stroke { get; } = stroke;
}

// 统一的删除入口：用户发起的删除都先过 StrokeErasing，撤销与重放直接改集合

public partial class InkCanvasNext
{
    /// <summary>
    /// 删除笔画前触发；可取消
    /// </summary>
    public event EventHandler<StrokeErasingEventArgs>? StrokeErasing;

    /// <summary>
    /// 删除指定笔画；事件取消的笔画保留，返回实际删除数
    /// </summary>
    internal int RemoveStrokes(IReadOnlyList<Stroke> strokes)
    {
        var remove = new StrokeCollection( );
        foreach (var stroke in strokes)
        {
            if (RaiseStrokeErasing(stroke))
            {
                remove.Add(stroke);
            }
        }

        if (remove.Count > 0)
        {
            InnerCanvas.Strokes.Remove(remove);
        }

        return remove.Count;
    }

    /// <summary>
    /// 用擦除结果替换一笔；事件取消时原笔画保留
    /// </summary>
    internal void ReplaceErasedStroke(Stroke stroke, StrokeCollection replacement)
    {
        if (!RaiseStrokeErasing(stroke))
        {
            return;
        }

        InnerCanvas.Strokes.Replace([stroke], replacement);
    }

    private bool RaiseStrokeErasing(Stroke stroke)
    {
        var e = new StrokeErasingEventArgs(stroke);
        StrokeErasing?.Invoke(this, e);
        return !e.Cancel;
    }

    private void OnInnerCanvasStrokeErasing(object? o, System.Windows.Controls.InkCanvasStrokeErasingEventArgs e)
    {
        var args = new StrokeErasingEventArgs(e.Stroke);
        StrokeErasing?.Invoke(this, args);

        if (args.Cancel)
        {
            e.Cancel = true;
        }
    }
}
