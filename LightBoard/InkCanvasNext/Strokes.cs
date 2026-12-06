using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    /// <summary>
    /// 墨迹集合被替换时触发
    /// </summary>
    public event EventHandler<StrokesReplacedEventArgs>? StrokesReplaced;

    /// <summary>
    /// 获取当前选中的笔画数量
    /// </summary>
    public int SelectedCount => selection.SelectedStrokes.Count;

    /// <summary>
    /// 获取当前选中的笔画快照；笔画实例与画布共享
    /// </summary>
    public IReadOnlyList<Stroke> SelectedStrokes => selection.SelectedStrokesSnapshot;

    /// <summary>
    /// 获取是否存在选中笔画
    /// </summary>
    public bool HasSelection => selection.HasSelection;

    /// <summary>
    /// 复制选中笔画到剪贴板，返回是否写入成功
    /// </summary>
    public bool CopySelected( )
    {
        if (!HasSelection)
        {
            return false;
        }

        try
        {
            var copy = new StrokeCollection([.. selection.SelectedStrokes.Select(s => s.Clone( ))]);
            using var stream = new MemoryStream( );
            copy.Save(stream);
            var data = new DataObject(StrokeCollection.InkSerializedFormat, stream);
            Clipboard.SetDataObject(data, true);
            return true;
        }
        catch (ExternalException)
        {
            return false;
        }
    }

    /// <summary>
    /// 剪切选中笔画到剪贴板并从画布删除，返回是否写入成功
    /// </summary>
    public bool CutSelected( )
    {
        if (!HasSelection || !CopySelected( ))
        {
            return false;
        }

        DeleteSelected( );
        return true;
    }

    /// <summary>
    /// 删除选中的笔画；处于盖章时同时退出盖章
    /// </summary>
    public void DeleteSelected( )
    {
        if (!HasSelection)
        {
            return;
        }

        // 复用选区快照，避免先复制成数组再构造集合的两次物化
        var selected = selection.SelectedStrokesArray;
        if (selected.Length == 0)
        {
            return;
        }

        if (RemoveStrokes(selected) == 0)
        {
            return;
        }

        // 盖章以选区为操作对象，选区删空后无事可做；清印章会走回 Ink 并清空选区
        DrawingAttributes = DrawingAttributes with { Stamp = StampAction.None };
    }

    /// <summary>
    /// 设置选中笔画的颜色
    /// </summary>
    /// <param name="color">笔迹颜色</param>
    public void SetSelectedColor(Color color)
    {
        RestyleSelection(attributes => attributes.Color = color);
    }

    /// <summary>
    /// 设置选中笔画的粗细
    /// </summary>
    /// <param name="thickness">笔迹粗细，DIP，同时写入宽与高；非正值或非有限值时忽略，超出允许范围的取值夹到边界</param>
    public void SetSelectedThickness(double thickness)
    {
        if (!double.IsFinite(thickness) || thickness <= 0)
        {
            return;
        }

        // 类型名被同名的工具属性遮住，取值上下限要写全名
        var width = Math.Clamp(
            thickness,
            System.Windows.Ink.DrawingAttributes.MinWidth,
            System.Windows.Ink.DrawingAttributes.MaxWidth);
        RestyleSelection(attributes => attributes.Width = attributes.Height = width);
    }

    private void RestyleSelection(Action<DrawingAttributes> change)
    {
        if (!HasSelection)
        {
            return;
        }

        List<(Stroke Stroke, DrawingAttributes Before, DrawingAttributes After)> items = [];
        foreach (var stroke in selection.SelectedStrokesArray)
        {
            var before = stroke.DrawingAttributes;
            var after = before.Clone( );
            change(after);

            // 属性没变不记一步，否则重复点同一档会挤掉真正的撤销步
            if (DrawingAttributesNext.AttributesEqual(before, after))
            {
                continue;
            }

            stroke.DrawingAttributes = after;
            items.Add((stroke, before, after));
        }

        if (items.Count == 0)
        {
            return;
        }

        PushChange(new AttributeChanges(items));
        selection.RecomputeBounds( );
        selection.Invalidate( );

        // 加粗后的外沿可以越出画布
        FitBounds(selection.Bounds);

        // 属性变更不增删笔画，仍要上报以更新外部脏标记与缩略图
        StrokesChanged?.Invoke(this, new InkCanvasStrokesChangedEventArgs([], [], transformOnly: true));
        RaiseViewOrSelectionChanged( );
    }

    /// <summary>
    /// 在指定位置克隆一份选区笔画
    /// </summary>
    public void StampCloneAt(Point point)
    {
        if (!HasSelection)
        {
            return;
        }

        // 深拷贝必须保留：落章要对副本平移并加入画布，浅引用会拖动原选中笔画
        var clone = new StrokeCollection([.. selection.SelectedStrokes.Select(s => s.Clone( ))]);
        CenterAt(clone, point);
        InnerCanvas.Strokes.Add(clone);
    }

    /// <summary>
    /// 获取剪贴板是否有可粘贴的墨迹；只读时为 false
    /// </summary>
    public bool CanPaste
    {
        get
        {
            if (IsReadOnly)
            {
                return false;
            }

            try
            {
                return Clipboard.ContainsData(StrokeCollection.InkSerializedFormat);
            }
            catch (ExternalException)
            {
                return false;
            }
        }
    }

    /// <summary>
    /// 把剪贴板中的墨迹粘贴到指定点，内容包围盒左上角与点重合；返回是否粘贴成功
    /// </summary>
    /// <param name="point">粘贴位置，内容坐标</param>
    public bool Paste(Point point)
    {
        if (IsReadOnly || !TryReadClipboardStrokes(out var strokes))
        {
            return false;
        }

        MoveTopLeftTo(strokes, point);
        InnerCanvas.Strokes.Add(strokes);
        return true;
    }

    /// <summary>
    /// 在指定位置粘贴剪贴板中的墨迹笔画，返回是否粘贴成功
    /// </summary>
    public bool StampPasteAt(Point point)
    {
        if (!TryReadClipboardStrokes(out var strokes))
        {
            return false;
        }

        CenterAt(strokes, point);
        InnerCanvas.Strokes.Add(strokes);
        return true;
    }

    private static bool TryReadClipboardStrokes(out StrokeCollection strokes)
    {
        strokes = [];

        try
        {
            if (!Clipboard.ContainsData(StrokeCollection.InkSerializedFormat))
            {
                return false;
            }

            var data = Clipboard.GetData(StrokeCollection.InkSerializedFormat);
            if (data is not MemoryStream ms)
            {
                return false;
            }

            ms.Position = 0;
            var loaded = new StrokeCollection(ms);
            if (loaded.Count == 0)
            {
                return false;
            }

            strokes = loaded;
            return true;
        }
        catch (ExternalException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static void MoveTopLeftTo(StrokeCollection strokes, Point point)
    {
        var bounds = strokes.GetBounds( );
        if (bounds.IsEmpty)
        {
            return;
        }

        var matrix = new Matrix(1, 0, 0, 1, point.X - bounds.Left, point.Y - bounds.Top);
        foreach (var stroke in strokes)
        {
            stroke.Transform(matrix, false);
        }
    }

    /// <summary>
    /// 把笔画落入当前视口：包围盒不完全在可见内容区域内时平移到视口中心，否则按原坐标保留
    /// </summary>
    public void EnsureStrokesVisible(StrokeCollection strokes)
    {
        // 布局完成前视口尺寸为 0，无法计算可见区域，此时不落位
        var visible = CurrentView.ContentRect(ViewportSize);
        if (visible.IsEmpty)
        {
            return;
        }

        var bounds = strokes.GetBounds( );
        if (bounds.IsEmpty)
        {
            return;
        }

        if (visible.Contains(bounds))
        {
            return;
        }

        CenterAt(strokes, new Point(visible.X + visible.Width / 2, visible.Y + visible.Height / 2));
    }

    private static void CenterAt(StrokeCollection strokes, Point point)
    {
        var bounds = strokes.GetBounds( );
        if (bounds.IsEmpty)
        {
            return;
        }

        var offsetX = point.X - (bounds.Left + bounds.Width / 2);
        var offsetY = point.Y - (bounds.Top + bounds.Height / 2);
        var matrix = new Matrix(1, 0, 0, 1, offsetX, offsetY);
        foreach (var stroke in strokes)
        {
            stroke.Transform(matrix, false);
        }
    }
}

/// <summary>
/// 墨迹集合替换的载荷
/// </summary>
public sealed class StrokesReplacedEventArgs(StrokeCollection newStrokes, StrokeCollection previousStrokes) : EventArgs
{
    /// <summary>
    /// 新的墨迹集合
    /// </summary>
    public StrokeCollection NewStrokes { get; } = newStrokes;

    /// <summary>
    /// 替换前的墨迹集合
    /// </summary>
    public StrokeCollection PreviousStrokes { get; } = previousStrokes;
}
