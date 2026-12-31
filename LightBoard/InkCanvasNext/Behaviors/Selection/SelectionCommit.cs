using System;
using System.Windows;
using System.Windows.Media;

using static InkCanvasNext.Geometry2D;

namespace InkCanvasNext;

// 手势结算：提交、事件、矩形改写与取消回滚

public partial class InkCanvasNext
{
    /// <summary>整段手势（含中途重建基线）作为单个撤销单元提交；取消时回滚整段</summary>
    private void CommitTransform( )
    {
        if (selectionTarget is not { Count: > 0 } || IsNearIdentity(selectionTotal))
        {
            return;
        }

        // 提交前取最终包围盒，供手柄吸附、事件改写与画布扩展
        selection.RecomputeBounds( );

        var editing = new SelectionEditingEventArgs(selectionBoundsBase, selection.Bounds);
        var moving = selectionGesture == SelectionGesture.Move;

        if (moving)
        {
            SelectionMoving?.Invoke(this, editing);
        }
        else
        {
            SelectionResizing?.Invoke(this, editing);
        }

        if (editing.Cancel)
        {
            RevertTransform( );
            return;
        }

        if (editing.NewRectangle != selection.Bounds)
        {
            ApplyRectTarget(selection.Bounds, editing.NewRectangle);
        }

        PushChange(new TransformChanges(selectionTarget, selectionTotal));

        // 选中内容可被拖到画布外：手势结束时按最终包围盒扩展，中途扩展只会放大画布
        FitBounds(selection.Bounds);

        // 变换不触发 StrokesChanged，手动上报以更新外部脏标记（无增删，仅 TransformOnly）
        StrokesChanged?.Invoke(
            this,
            new InkCanvasStrokesChangedEventArgs([], [], transformOnly: true));

        if (moving)
        {
            SelectionMoved?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            SelectionResized?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// 把当前包围盒映射到事件给出的目标矩形；只含平移与分轴缩放
    /// </summary>
    private void ApplyRectTarget(Rect current, Rect target)
    {
        if (current.IsEmpty || current.Width <= 0 || current.Height <= 0
            || target.IsEmpty || target.Width <= 0 || target.Height <= 0)
        {
            return;
        }

        var scaleX = target.Width / current.Width;
        var scaleY = target.Height / current.Height;
        if (!double.IsFinite(scaleX) || !double.IsFinite(scaleY))
        {
            return;
        }

        var matrix = Matrix.Identity;
        matrix.Translate(-current.X, -current.Y);
        matrix.Scale(scaleX, scaleY);
        matrix.Translate(target.X, target.Y);

        foreach (var stroke in selectionTarget!)
        {
            stroke.Transform(matrix, false);
        }

        selectionTotal *= matrix;
        selection.RecomputeBounds( );
    }

    private void RevertTransform( )
    {
        if (selectionTarget is not { Count: > 0 } || !selectionTotal.HasInverse)
        {
            return;
        }

        var inverse = selectionTotal;
        inverse.Invert( );

        foreach (var stroke in selectionTarget)
        {
            stroke.Transform(inverse, false);
        }

        selection.RecomputeBounds( );
    }
}
