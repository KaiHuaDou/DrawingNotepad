using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

using InkCanvasNext;

namespace LightBoard;

/// <summary>
/// 形状按钮排：勾选、双击固定与点选写入会话，主窗口与批注栏共用
/// </summary>
public partial class ShapeToolBar : UserControl
{
    public ShapeToolBar( )
    {
        InitializeComponent( );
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

            field?.Changed -= SessionChanged;
            field = value;
            field?.Changed += SessionChanged;

            Render( );
        }
    }

    /// <summary>
    /// 工具栏是否可用；批注栏穿透时为 false，全部不勾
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
            Render( );
        }
    } = true;

    /// <summary>
    /// 按种类取形状按钮
    /// </summary>
    public RadioButton RadioOf(ShapeKind kind)
    {
        return kind switch
        {
            ShapeKind.Line => LineRadio,
            ShapeKind.Arrow => ArrowLineRadio,
            ShapeKind.Rectangle => RectangleRadio,
            ShapeKind.Circle => CircleRadio,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "未实现的形状")
        };
    }

    private void ShapeRowPreviewMouseDown(object o, MouseButtonEventArgs e)
    {
        Tools?.ShapeDoubleClick = e.ClickCount >= 2;
    }

    private void ShapeRadioClick(object o, RoutedEventArgs e)
    {
        if (Tools is null || o is not RadioButton radio || ToolValue.GetShapeKind(radio) is not { } kind)
        {
            return;
        }

        var doubleClick = Tools.ShapeDoubleClick;
        Tools.ShapeDoubleClick = false;

        if (doubleClick)
        {
            Tools.PinShape(kind);
            return;
        }

        Tools.Shape = kind;
    }

    private void SessionChanged(object? o, EventArgs e)
    {
        Render( );
    }

    private void Render( )
    {
        var tool = Tools;
        var shape = Active && tool is not null && tool.Mode == InkCanvasNextMode.Shape;
        var kind = shape ? tool!.Shape : default;
        var kept = shape && tool!.ShapeKeep;

        LineRadio.IsChecked = shape && kind == ShapeKind.Line;
        ArrowLineRadio.IsChecked = shape && kind == ShapeKind.Arrow;
        RectangleRadio.IsChecked = shape && kind == ShapeKind.Rectangle;
        CircleRadio.IsChecked = shape && kind == ShapeKind.Circle;

        ToolValue.SetShapeKept(LineRadio, kept && kind == ShapeKind.Line);
        ToolValue.SetShapeKept(ArrowLineRadio, kept && kind == ShapeKind.Arrow);
        ToolValue.SetShapeKept(RectangleRadio, kept && kind == ShapeKind.Rectangle);
        ToolValue.SetShapeKept(CircleRadio, kept && kind == ShapeKind.Circle);
    }
}
