using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Ink;

namespace InkCanvasNext;

/// <summary>
/// 选区变化前的载荷
/// </summary>
public sealed class SelectionChangingEventArgs : CancelEventArgs
{
    /// <summary>
    /// 即将选中的笔画；置空按空集合处理
    /// </summary>
    public IReadOnlyList<Stroke> Strokes
    {
        get;
        set => field = value ?? [];
    }

    /// <summary>
    /// 以指定笔画创建载荷
    /// </summary>
    public SelectionChangingEventArgs(IReadOnlyList<Stroke> strokes)
    {
        Strokes = strokes;
    }
}

/// <summary>
/// 选区移动或缩放结束前的载荷
/// </summary>
public sealed class SelectionEditingEventArgs(Rect oldRectangle, Rect newRectangle) : CancelEventArgs
{
    /// <summary>
    /// 手势开始时的选区包围盒，内容坐标
    /// </summary>
    public Rect OldRectangle { get; } = oldRectangle;

    /// <summary>
    /// 手势结束时的目标包围盒，内容坐标；可改写，宽或高非正时忽略
    /// </summary>
    public Rect NewRectangle { get; set; } = newRectangle;
}

public partial class InkCanvasNext
{
    /// <summary>
    /// 选区变化前触发；可取消或改写集合
    /// </summary>
    public event EventHandler<SelectionChangingEventArgs>? SelectionChanging;

    /// <summary>
    /// 选区移动结束前触发；可取消或改写目标矩形
    /// </summary>
    public event EventHandler<SelectionEditingEventArgs>? SelectionMoving;

    /// <summary>
    /// 选区移动完成后触发
    /// </summary>
    public event EventHandler? SelectionMoved;

    /// <summary>
    /// 选区缩放或旋转结束前触发；可取消或改写目标矩形
    /// </summary>
    public event EventHandler<SelectionEditingEventArgs>? SelectionResizing;

    /// <summary>
    /// 选区缩放或旋转完成后触发
    /// </summary>
    public event EventHandler? SelectionResized;

    internal bool ApplySelectionChange(IReadOnlyList<Stroke> requested, out IReadOnlyList<Stroke> selected)
    {
        var e = new SelectionChangingEventArgs(requested);
        SelectionChanging?.Invoke(this, e);
        selected = e.Strokes;
        return !e.Cancel;
    }
}
