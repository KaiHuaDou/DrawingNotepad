using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

using InkCanvasNext;

namespace LightBoard;

/// <summary>
/// 选区工具条：跟随选区显示，包含复制、剪切、删除、克隆、旋转、翻转与样式调整
/// </summary>
public partial class SelectionToolBar : UserControl
{
    private readonly TranslateTransform offset = new( );
    private Size? toolbarSize;
    private bool positioning;
    private double positionX = double.NaN;
    private double positionY;

    public SelectionToolBar( )
    {
        InitializeComponent( );
        RenderTransform = offset;
    }

    internal ToolSession? Tools
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
            {
                return;
            }

            if (field is not null)
            {
                field.Changed -= ToolsChanged;
                field.Canvas.SelectionChanged -= CanvasSelectionChanged;
                field.Canvas.StrokesChanged -= CanvasStrokesChanged;
                field.Canvas.ViewOrSelectionChanged -= CanvasViewOrSelectionChanged;
                SelectionColorBar.Tools = null;
            }

            field = value;

            if (field is not null)
            {
                field.Changed += ToolsChanged;
                field.Canvas.SelectionChanged += CanvasSelectionChanged;
                field.Canvas.StrokesChanged += CanvasStrokesChanged;
                field.Canvas.ViewOrSelectionChanged += CanvasViewOrSelectionChanged;
                BindCommands(field.Canvas);
                SelectionColorBar.Tools = field;
                Render( );
                UpdateVisibility( );
            }
        }
    }

    /// <summary>
    /// 工具条是否可用；批注栏穿透时为 false，隐藏并清空勾选
    /// </summary>
    public bool Active
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            SelectionColorBar.Active = value;
            Render( );
            UpdateVisibility( );
        }
    } = true;

    /// <summary>
    /// 工具栏倍率，作用于控件布局尺寸
    /// </summary>
    public double Scale
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            if (value == 1)
            {
                LayoutTransform = null;
            }
            else
            {
                var transform = new ScaleTransform(value, value);
                transform.Freeze( );
                LayoutTransform = transform;
            }

            toolbarSize = null;
            UpdatePosition( );
        }
    } = 1;

    private void BindCommands(InkCanvasNext.InkCanvasNext canvas)
    {
        BindCommand(CopyButton, InkCanvasNextCommands.Copy, canvas);
        BindCommand(CutButton, InkCanvasNextCommands.Cut, canvas);
        BindCommand(DeleteButton, InkCanvasNextCommands.Delete, canvas);
        BindCommand(RotateClockwiseButton, InkCanvasNextCommands.RotateClockwise, canvas);
        BindCommand(RotateCounterClockwiseButton, InkCanvasNextCommands.RotateCounterClockwise, canvas);
        BindCommand(FlipHorizontalButton, InkCanvasNextCommands.FlipHorizontal, canvas);
        BindCommand(FlipVerticalButton, InkCanvasNextCommands.FlipVertical, canvas);
    }

    // 工具栏按钮与画布不在同一条路由上，不指定目标就找不到画布的命令绑定
    private static void BindCommand(ButtonBase button, RoutedCommand command, InkCanvasNext.InkCanvasNext canvas)
    {
        // 先给目标再给命令：命令赋值时就会查一次 CanExecute，此时目标必须已就位
        button.CommandTarget = canvas;
        button.Command = command;
    }

    private void Render( )
    {
        var active = Active && Tools is not null;
        CloneButton.IsChecked = active && Tools?.Stamp == StampAction.Clone;

        var thickness = active ? Tools?.SelectedThickness : null;
        if (thickness is { } width)
        {
            SelectionThicknessSlider.Value = width;
        }

        SelectionThicknessSlider.Selected = thickness is not null;
    }

    private void CloneClick(object o, RoutedEventArgs e)
    {
        Tools?.SetStamp(StampAction.Clone, CloneButton.IsChecked == true);
    }

    private void SelectionStyleToggleClick(object o, RoutedEventArgs e)
    {
        var expanded = SelectionStyleToggle.IsChecked == true;
        SelectionStyleToggle.Tag = expanded ? "\uF2A4" : "\uF2B7";
        SelectionStyleRow.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;

        // 尺寸参与定位：显隐后按新尺寸重新测量并贴合选区
        toolbarSize = null;
        Render( );
        UpdatePosition( );
    }

    private void SelectionThicknessValueChanged(object o, EventArgs e)
    {
        Tools?.SetSelectedThickness(SelectionThicknessSlider.Value);
    }

    private void ToolsChanged(object? o, EventArgs e)
    {
        Render( );
    }

    private void CanvasSelectionChanged(object? o, EventArgs e)
    {
        UpdateVisibility( );
    }

    private void CanvasStrokesChanged(object? o, InkCanvasStrokesChangedEventArgs e)
    {
        UpdateVisibility( );
    }

    private void CanvasViewOrSelectionChanged(object? o, EventArgs e)
    {
        UpdatePosition( );
    }
}
