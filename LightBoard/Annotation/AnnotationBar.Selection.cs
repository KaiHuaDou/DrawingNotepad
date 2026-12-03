using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

using InkCanvasNext;

namespace LightBoard;

// 选区工具条：跟随定位、样式同步、命令与快捷键
public partial class AnnotationBar
{
    private const string SelectionColorGroup = "SelectionColorGroup";

    private Size? selectionBorderSize;
    private bool selectionBorderUpdating;

    private readonly TranslateTransform selectionBorderOffset = new( );
    private double selectionBorderX = double.NaN;
    private double selectionBorderY;

    private Size MeasureSelectionBorder( )
    {
        SelectionBorder.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = SelectionBorder.DesiredSize;
        // DesiredSize 已含倍率；ActualWidth/ActualHeight 是放大前的尺寸，需补偿到父空间
        if (size.Width <= 0)
        {
            size.Width = SelectionBorder.ActualWidth * toolbarScale;
        }

        if (size.Height <= 0)
        {
            size.Height = SelectionBorder.ActualHeight * toolbarScale;
        }

        return size;
    }

    /// <summary>
    /// 把选区工具栏吸附到选区包围盒左下角；下方放不下则移到选区上方，位置夹紧到可视区
    /// </summary>
    private void UpdateSelectionBorderPosition( )
    {
        // 穿透时窗口在批注栏外不存在，选区工具条一概不显示
        if (cursorMode || selectionBorderUpdating)
        {
            return;
        }

        selectionBorderUpdating = true;
        try
        {
            if (SelectionBorder.Parent is not UIElement parent)
            {
                return;
            }

            var bounds = Ink.GetSelectionScreenBounds(parent);
            var viewport = Ink.GetCanvasViewportBounds(parent);
            if (bounds is not Rect b || viewport is not Rect vp)
            {
                SelectionBorder.Visibility = Visibility.Collapsed;
                return;
            }

            // 只保留选区在可视区内的部分；完全不可见则隐藏工具栏（避免贴边/残影）
            var visible = b;
            visible.Intersect(vp);
            if (visible.IsEmpty)
            {
                SelectionBorder.Visibility = Visibility.Collapsed;
                return;
            }

            SelectionBorder.Visibility = Visibility.Visible;

            var size = selectionBorderSize ??= MeasureSelectionBorder( );
            var w = size.Width;
            var h = size.Height;

            // 吸附到选区可见部分左下角；下方放不下则移到选区上方
            var x = visible.Left;
            var y = visible.Bottom + InkCanvasNext.InkCanvasNext.SelectionToolbarGap;
            if (y + h > vp.Bottom)
            {
                y = visible.Top - h - InkCanvasNext.InkCanvasNext.SelectionToolbarGap;
            }

            // 双向夹紧到可视区，保证工具栏完全可见
            x = Math.Clamp(x, vp.Left, Math.Max(vp.Left, vp.Right - w));
            y = Math.Clamp(y, vp.Top, Math.Max(vp.Top, vp.Bottom - h));

            // 渲染变换只影响合成，不触发测量与排列；不足半个 DIP 的抖动不写
            if (Math.Abs(x - selectionBorderX) < 0.5 && Math.Abs(y - selectionBorderY) < 0.5)
            {
                return;
            }

            selectionBorderX = x;
            selectionBorderY = y;
            selectionBorderOffset.X = x;
            selectionBorderOffset.Y = y;
        }
        finally
        {
            selectionBorderUpdating = false;
        }
    }

    // 穿透时窗口在批注栏外不存在，选区工具条跟着收起
    private void UpdateSelectionBorderVisibility( )
    {
        if (cursorMode || Ink.DrawingAttributes.Mode != InkCanvasNextMode.Select || Ink.SelectedCount == 0)
        {
            SelectionBorder.Visibility = Visibility.Collapsed;
            return;
        }

        SelectionBorder.Visibility = Visibility.Visible;
        UpdateSelectionBorderPosition( );
    }

    private void CanvasNextSelectionChanged(object? o, EventArgs e)
    {
        TrackSelectionSession( );
        SyncSelectionStyle( );
        UpdateSelectionBorderVisibility( );
    }

    private void CanvasNextStrokesChanged(object? o, InkCanvasStrokesChangedEventArgs e)
    {
        UpdateSelectionBorderVisibility( );
    }

    private void SelectionStyleToggleClick(object o, RoutedEventArgs e)
    {
        var expanded = SelectionStyleToggle.IsChecked == true;
        SelectionStyleToggle.Tag = expanded ? "\uE70D" : "\uE70E";
        SelectionStyleRow.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;

        // 尺寸参与定位：显隐后按新尺寸重新测量并贴合选区
        selectionBorderSize = null;
        SyncSelectionStyle( );
        UpdateSelectionBorderPosition( );
    }

    private void SelectionColorClick(object o, RoutedEventArgs e)
    {
        if (o is not RadioButton { Background: SolidColorBrush brush })
        {
            return;
        }

        Ink.SetSelectedColor(brush.Color);
    }

    private void SelectionThicknessClick(object o, RoutedEventArgs e)
    {
        if (o is not RadioButton radio)
        {
            return;
        }

        Ink.SetSelectedThickness(radio.MinWidth);
    }

    /// <summary>
    /// 勾选反映选中笔画的共同颜色与粗细；混色或没有对应档位时全不勾
    /// </summary>
    private void SyncSelectionStyle( )
    {
        var strokes = Ink.SelectedStrokes;
        var hasColor = TryUniform(strokes, stroke => stroke.DrawingAttributes.Color, out var color);
        var hasThickness = TryUniform(strokes, stroke => stroke.DrawingAttributes.Width, out var thickness);

        foreach (var child in SelectionStyleRow.Children)
        {
            if (child is not RadioButton radio)
            {
                continue;
            }

            radio.IsChecked = radio.GroupName == SelectionColorGroup
                ? hasColor && radio.Background is SolidColorBrush brush && brush.Color == color
                : hasThickness && radio.MinWidth == thickness;
        }
    }

    /// <summary>
    /// 全部选中笔画的读取值一致时返回 true
    /// </summary>
    private static bool TryUniform<T>(IReadOnlyList<Stroke> strokes, Func<Stroke, T> read, out T value)
    {
        value = default!;
        if (strokes.Count == 0)
        {
            return false;
        }

        var first = read(strokes[0]);
        value = first;
        return strokes.All(stroke => EqualityComparer<T>.Default.Equals(read(stroke), first));
    }

    // 快捷键挂在窗口上并指向画布：键盘输入不依赖画布是否拿到焦点
    private void InitializeCommands( )
    {
        AddKeyBinding(InkCanvasNextCommands.Undo, Key.Z, ModifierKeys.Control);
        AddKeyBinding(InkCanvasNextCommands.Redo, Key.Y, ModifierKeys.Control);
        AddKeyBinding(InkCanvasNextCommands.Redo, Key.Z, ModifierKeys.Control | ModifierKeys.Shift);
        AddKeyBinding(InkCanvasNextCommands.Delete, Key.Delete, ModifierKeys.None);
        AddKeyBinding(InkCanvasNextCommands.Copy, Key.C, ModifierKeys.Control);
        AddKeyBinding(InkCanvasNextCommands.Cut, Key.X, ModifierKeys.Control);
        AddKeyBinding(InkCanvasNextCommands.Paste, Key.V, ModifierKeys.Control);
        AddKeyBinding(InkCanvasNextCommands.SelectAll, Key.A, ModifierKeys.Control);
        AddKeyBinding(InkCanvasNextCommands.NudgeLeft, Key.Left, ModifierKeys.None);
        AddKeyBinding(InkCanvasNextCommands.NudgeLeft, Key.Left, ModifierKeys.Shift);
        AddKeyBinding(InkCanvasNextCommands.NudgeRight, Key.Right, ModifierKeys.None);
        AddKeyBinding(InkCanvasNextCommands.NudgeRight, Key.Right, ModifierKeys.Shift);
        AddKeyBinding(InkCanvasNextCommands.NudgeUp, Key.Up, ModifierKeys.None);
        AddKeyBinding(InkCanvasNextCommands.NudgeUp, Key.Up, ModifierKeys.Shift);
        AddKeyBinding(InkCanvasNextCommands.NudgeDown, Key.Down, ModifierKeys.None);
        AddKeyBinding(InkCanvasNextCommands.NudgeDown, Key.Down, ModifierKeys.Shift);
        AddKeyBinding(InkCanvasNextCommands.Duplicate, Key.D, ModifierKeys.Control);

        BindCommand(UndoButton, InkCanvasNextCommands.Undo);
        BindCommand(RedoButton, InkCanvasNextCommands.Redo);
        BindCommand(CopyButton, InkCanvasNextCommands.Copy);
        BindCommand(CutButton, InkCanvasNextCommands.Cut);
        BindCommand(DeleteButton, InkCanvasNextCommands.Delete);
        BindCommand(RotateClockwiseButton, InkCanvasNextCommands.RotateClockwise);
        BindCommand(RotateCounterClockwiseButton, InkCanvasNextCommands.RotateCounterClockwise);
        BindCommand(FlipHorizontalButton, InkCanvasNextCommands.FlipHorizontal);
        BindCommand(FlipVerticalButton, InkCanvasNextCommands.FlipVertical);

        CommandManager.AddPreviewExecutedHandler(this, BarPreviewExecuted);
    }

    private void AddKeyBinding(RoutedCommand command, Key key, ModifierKeys modifiers)
    {
        InputBindings.Add(new KeyBinding(command, key, modifiers) { CommandTarget = Ink });
    }

    // 工具栏按钮与画布不在同一条路由上，不指定目标就找不到画布的命令绑定
    private void BindCommand(ButtonBase button, RoutedCommand command)
    {
        // 先给目标再给命令：命令赋值时就会查一次 CanExecute，此时目标必须已就位
        button.CommandTarget = Ink;
        button.Command = command;
    }

    // 删除与剪切只做画布动作，执行前由窗口退出盖章
    private void BarPreviewExecuted(object sender, ExecutedRoutedEventArgs e)
    {
        if (e.Command == InkCanvasNextCommands.Delete || e.Command == InkCanvasNextCommands.Cut)
        {
            Ink.DrawingAttributes = Ink.DrawingAttributes with { Stamp = StampAction.None };
        }
    }
}
