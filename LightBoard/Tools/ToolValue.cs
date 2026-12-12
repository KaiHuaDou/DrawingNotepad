using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using DependencyPropertyGenerator;

using InkCanvasNext;

namespace LightBoard;

// 工具按钮的视图元数据：图标留在 Tag，工具值走附加属性，分组名与比对都集中在这里
[AttachedDependencyProperty<InkCanvasNextMode, DependencyObject>("Mode", DefaultValue = InkCanvasNextMode.Ink)]
[AttachedDependencyProperty<double, DependencyObject>("Thickness", DefaultValue = 3.0)]
[AttachedDependencyProperty<ShapeKind?, DependencyObject>("ShapeKind")]
[AttachedDependencyProperty<bool, DependencyObject>("ShapeKept")]
public static partial class ToolValue
{
    public const string ColorGroup = "ColorGroup";

    public const string ThicknessGroup = "ThicknessGroup";

    public const string SelectionColorGroup = "SelectionColorGroup";

    /// <summary>
    /// 色块按钮是否代表指定颜色
    /// </summary>
    public static bool Matches(RadioButton radio, Color color)
    {
        return radio.Background is SolidColorBrush brush && brush.Color == color;
    }

    /// <summary>
    /// 粗细按钮是否代表指定宽度
    /// </summary>
    public static bool Matches(RadioButton radio, double thickness)
    {
        return GetThickness(radio) == thickness;
    }
}
