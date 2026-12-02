using System;
using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

using static System.Math;

namespace InkCanvasNext;

// 选区变换命令：旋转、翻转、方向键微调与复制副本

public static partial class InkCanvasNextCommands
{
    /// <summary>
    /// 绕选区中心顺时针旋转 90 度
    /// </summary>
    public static readonly RoutedUICommand RotateClockwise = new(
        "顺时针旋转",
        nameof(RotateClockwise),
        typeof(InkCanvasNextCommands));

    /// <summary>
    /// 绕选区中心逆时针旋转 90 度
    /// </summary>
    public static readonly RoutedUICommand RotateCounterClockwise = new(
        "逆时针旋转",
        nameof(RotateCounterClockwise),
        typeof(InkCanvasNextCommands));

    /// <summary>
    /// 沿竖直轴镜像
    /// </summary>
    public static readonly RoutedUICommand FlipHorizontal = new(
        "水平翻转",
        nameof(FlipHorizontal),
        typeof(InkCanvasNextCommands));

    /// <summary>
    /// 沿水平轴镜像
    /// </summary>
    public static readonly RoutedUICommand FlipVertical = new(
        "垂直翻转",
        nameof(FlipVertical),
        typeof(InkCanvasNextCommands));

    /// <summary>
    /// 向左微调选区；按住 Shift 时步长放大
    /// </summary>
    public static readonly RoutedUICommand NudgeLeft = new(
        "向左微调",
        nameof(NudgeLeft),
        typeof(InkCanvasNextCommands),
        [
            new KeyGesture(Key.Left),
            new KeyGesture(Key.Left, ModifierKeys.Shift)
        ]);

    /// <summary>
    /// 向右微调选区；按住 Shift 时步长放大
    /// </summary>
    public static readonly RoutedUICommand NudgeRight = new(
        "向右微调",
        nameof(NudgeRight),
        typeof(InkCanvasNextCommands),
        [
            new KeyGesture(Key.Right),
            new KeyGesture(Key.Right, ModifierKeys.Shift)
        ]);

    /// <summary>
    /// 向上微调选区；按住 Shift 时步长放大
    /// </summary>
    public static readonly RoutedUICommand NudgeUp = new(
        "向上微调",
        nameof(NudgeUp),
        typeof(InkCanvasNextCommands),
        [
            new KeyGesture(Key.Up),
            new KeyGesture(Key.Up, ModifierKeys.Shift)
        ]);

    /// <summary>
    /// 向下微调选区；按住 Shift 时步长放大
    /// </summary>
    public static readonly RoutedUICommand NudgeDown = new(
        "向下微调",
        nameof(NudgeDown),
        typeof(InkCanvasNextCommands),
        [
            new KeyGesture(Key.Down),
            new KeyGesture(Key.Down, ModifierKeys.Shift)
        ]);

    /// <summary>
    /// 复制选区并偏移，新副本成为选区
    /// </summary>
    public static readonly RoutedUICommand Duplicate = new(
        "复制副本",
        nameof(Duplicate),
        typeof(InkCanvasNextCommands),
        [new KeyGesture(Key.D, ModifierKeys.Control)]);
}

public partial class InkCanvasNext
{
    private void InitializeSelectionCommands( )
    {
        CommandBindings.Add(new CommandBinding(InkCanvasNextCommands.RotateClockwise, RotateClockwiseExecuted, SelectionCanExecute));
        CommandBindings.Add(new CommandBinding(InkCanvasNextCommands.RotateCounterClockwise, RotateCounterClockwiseExecuted, SelectionCanExecute));
        CommandBindings.Add(new CommandBinding(InkCanvasNextCommands.FlipHorizontal, FlipHorizontalExecuted, SelectionCanExecute));
        CommandBindings.Add(new CommandBinding(InkCanvasNextCommands.FlipVertical, FlipVerticalExecuted, SelectionCanExecute));
        CommandBindings.Add(new CommandBinding(InkCanvasNextCommands.NudgeLeft, NudgeLeftExecuted, SelectionCanExecute));
        CommandBindings.Add(new CommandBinding(InkCanvasNextCommands.NudgeRight, NudgeRightExecuted, SelectionCanExecute));
        CommandBindings.Add(new CommandBinding(InkCanvasNextCommands.NudgeUp, NudgeUpExecuted, SelectionCanExecute));
        CommandBindings.Add(new CommandBinding(InkCanvasNextCommands.NudgeDown, NudgeDownExecuted, SelectionCanExecute));
        CommandBindings.Add(new CommandBinding(InkCanvasNextCommands.Duplicate, DuplicateExecuted, SelectionCanExecute));
    }

    private void RotateClockwiseExecuted(object o, ExecutedRoutedEventArgs e)
    {
        ApplySelectionRotation(90);
        e.Handled = true;
    }

    private void RotateCounterClockwiseExecuted(object o, ExecutedRoutedEventArgs e)
    {
        ApplySelectionRotation(-90);
        e.Handled = true;
    }

    private void FlipHorizontalExecuted(object o, ExecutedRoutedEventArgs e)
    {
        ApplySelectionMirror(horizontal: true);
        e.Handled = true;
    }

    private void FlipVerticalExecuted(object o, ExecutedRoutedEventArgs e)
    {
        ApplySelectionMirror(horizontal: false);
        e.Handled = true;
    }

    private void NudgeLeftExecuted(object o, ExecutedRoutedEventArgs e)
    {
        NudgeSelection(-1, 0);
        e.Handled = true;
    }

    private void NudgeRightExecuted(object o, ExecutedRoutedEventArgs e)
    {
        NudgeSelection(1, 0);
        e.Handled = true;
    }

    private void NudgeUpExecuted(object o, ExecutedRoutedEventArgs e)
    {
        NudgeSelection(0, -1);
        e.Handled = true;
    }

    private void NudgeDownExecuted(object o, ExecutedRoutedEventArgs e)
    {
        NudgeSelection(0, 1);
        e.Handled = true;
    }

    private void DuplicateExecuted(object o, ExecutedRoutedEventArgs e)
    {
        DuplicateSelection( );
        e.Handled = true;
    }

    private void SelectionCanExecute(object o, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = HasSelection && !IsReadOnly;
    }

    private void ApplySelectionRotation(double degrees)
    {
        if (!selection.HasSelection)
        {
            return;
        }

        var center = selection.Bounds;
        var matrix = Matrix.Identity;
        matrix.RotateAt(degrees, center.Left + center.Width / 2, center.Top + center.Height / 2);
        ApplySelectionMatrix(matrix);
    }

    private void ApplySelectionMirror(bool horizontal)
    {
        if (!selection.HasSelection)
        {
            return;
        }

        var center = selection.Bounds;
        var matrix = Matrix.Identity;
        matrix.ScaleAt(
            horizontal ? -1 : 1,
            horizontal ? 1 : -1,
            center.Left + center.Width / 2,
            center.Top + center.Height / 2);
        ApplySelectionMatrix(matrix);
    }

    private void NudgeSelection(double dx, double dy)
    {
        var step = (Keyboard.Modifiers & ModifierKeys.Shift) != 0
            ? SelectionArrowStepShift
            : SelectionArrowStep;

        var scale = Max(CurrentScale, 1e-6);
        ApplySelectionMatrix(new Matrix(1, 0, 0, 1, dx * step / scale, dy * step / scale));
    }

    /// <summary>
    /// 把矩阵施加到选区笔画，作为一个撤销单元提交
    /// </summary>
    private void ApplySelectionMatrix(Matrix matrix)
    {
        if (IsReadOnly || !selection.HasSelection || !matrix.HasInverse)
        {
            return;
        }

        var target = selection.SelectedStrokesArray;
        foreach (var stroke in target)
        {
            stroke.Transform(matrix, false);
        }

        selection.RecomputeBounds( );
        selection.Invalidate( );
        PushChange(new TransformChanges(target, matrix));
        FitBounds(selection.Bounds);

        StrokesChanged?.Invoke(this, new InkCanvasStrokesChangedEventArgs([], [], transformOnly: true));
        RaiseViewOrSelectionChanged( );
    }

    private void DuplicateSelection( )
    {
        if (IsReadOnly || !selection.HasSelection)
        {
            return;
        }

        var offset = SelectionDuplicateOffset / Max(CurrentScale, 1e-6);
        var clone = new StrokeCollection([.. selection.SelectedStrokes.Select(s => s.Clone( ))]);
        var matrix = new Matrix(1, 0, 0, 1, offset, offset);

        foreach (var stroke in clone)
        {
            stroke.Transform(matrix, false);
        }

        InnerCanvas.Strokes.Add(clone);
        selection.SetStrokes(clone);
        RaiseViewOrSelectionChanged( );
    }
}
