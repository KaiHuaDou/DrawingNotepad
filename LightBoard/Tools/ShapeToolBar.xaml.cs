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
    private static readonly ShapeKind[] ShapeKinds = Enum.GetValues<ShapeKind>( );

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
            ShapeKind.Segment => SegmentRadio,
            ShapeKind.Ray => RayRadio,
            ShapeKind.Line => LineRadio,
            ShapeKind.Arrow => ArrowLineRadio,
            ShapeKind.Rectangle => RectangleRadio,
            ShapeKind.Circle => CircleRadio,
            ShapeKind.DashedLine => DashedLineRadio,
            ShapeKind.CoordinateSystem => CoordinateSystemRadio,
            ShapeKind.Ellipse => EllipseRadio,
            ShapeKind.Hyperbola => HyperbolaRadio,
            ShapeKind.Parabola => ParabolaRadio,
            ShapeKind.Cone => ConeRadio,
            ShapeKind.Cylinder => CylinderRadio,
            ShapeKind.Cube => CubeRadio,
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

        foreach (var shapeKind in ShapeKinds)
        {
            var radio = RadioOf(shapeKind);
            radio.IsChecked = shape && shapeKind == kind;
            ToolValue.SetShapeKept(radio, kept && shapeKind == kind);
        }
    }
}
