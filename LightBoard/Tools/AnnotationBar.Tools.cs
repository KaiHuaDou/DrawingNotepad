using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

using InkCanvasNext;

namespace LightBoard;

// 工具条与选区工具条的视图层：点击翻译成 ToolSession 的调用，会话状态渲染回控件
public partial class AnnotationBar
{
    private ToolSession Tools { get; }

    private void RenderTools( )
    {
        var tool = Tools;

        // 穿透时窗口不接输入，工具控件全部不勾
        var active = !cursorMode;

        HighlighterToggle.IsChecked = active && tool.IsHighlighter;
        LaserPenToggle.IsChecked = active && tool.Laser;
        CloneButton.IsChecked = active && tool.Stamp == StampAction.Clone;
        PasteButton.IsChecked = active && tool.Stamp == StampAction.Paste;
        EraseAreaRadio.IsChecked = active && tool.Mode == InkCanvasNextMode.EraseArea;
        EraseStrokeRadio.IsChecked = active && tool.Mode == InkCanvasNextMode.EraseStroke;
        SelectRadio.IsChecked = active && tool.Mode == InkCanvasNextMode.Select;
        var shape = active && tool.Mode == InkCanvasNextMode.Shape;
        LineRadio.IsChecked = shape && tool.Shape == ShapeKind.Line;
        ArrowLineRadio.IsChecked = shape && tool.Shape == ShapeKind.Arrow;
        RectangleRadio.IsChecked = shape && tool.Shape == ShapeKind.Rectangle;
        CircleRadio.IsChecked = shape && tool.Shape == ShapeKind.Circle;

        var kept = shape && tool.ShapeKeep;
        ToolValue.SetShapeKept(LineRadio, kept && tool.Shape == ShapeKind.Line);
        ToolValue.SetShapeKept(ArrowLineRadio, kept && tool.Shape == ShapeKind.Arrow);
        ToolValue.SetShapeKept(RectangleRadio, kept && tool.Shape == ShapeKind.Rectangle);
        ToolValue.SetShapeKept(CircleRadio, kept && tool.Shape == ShapeKind.Circle);

        foreach (var radio in ColorRow.Children.OfType<RadioButton>( ).Where(r => r.GroupName == ToolValue.ColorGroup))
        {
            radio.IsChecked = active && tool.IsPen && ToolValue.Matches(radio, tool.Color);
        }

        ThicknessSlider.Value = tool.Thickness;
        ThicknessSlider.Selected = active && tool.IsPen;

        RenderSelectionStyle( );
    }

    // 勾选反映选中笔画的共同颜色与粗细；混色、没有对应档位或穿透时全不勾
    private void RenderSelectionStyle( )
    {
        var color = Tools.SelectedColor;
        var thickness = Tools.SelectedThickness;

        foreach (var radio in SelectionStyleRow.Children.OfType<RadioButton>( ))
        {
            var match = radio.GroupName == ToolValue.SelectionColorGroup
                ? color is { } value && ToolValue.Matches(radio, value)
                : thickness is { } width && ToolValue.Matches(radio, width);
            radio.IsChecked = !cursorMode && match;
        }
    }

    private void HighlighterBoxClicked(object o, RoutedEventArgs e)
    {
        Tools.SetHighlighter(HighlighterToggle.IsChecked == true);
    }

    private void LaserPenClick(object o, RoutedEventArgs e)
    {
        Tools.Laser = LaserPenToggle.IsChecked == true;
    }

    private void CloneClick(object o, RoutedEventArgs e)
    {
        Tools.SetStamp(StampAction.Clone, CloneButton.IsChecked == true);
    }

    private void ColorRadioChecked(object o, RoutedEventArgs e)
    {
        if (o is not RadioButton { Background: SolidColorBrush brush })
        {
            return;
        }

        Tools.SetColor(brush.Color);
    }

    private void EraseAll(object o, RoutedEventArgs e)
    {
        Tools.Clear( );
    }

    // 工具（擦除/选择）与形状（线/圆）是同一排他单选组（EditGroup）：
    // 点选即激活；再点当前已激活的选项回退到画笔
    private void ModeRadioChecked(object o, RoutedEventArgs e)
    {
        if (o is not RadioButton radio)
        {
            return;
        }

        var doubleClick = Tools.ShapeDoubleClick;
        Tools.ShapeDoubleClick = false;

        if (ToolValue.GetShapeKind(radio) is { } kind)
        {
            if (doubleClick)
            {
                Tools.PinShape(kind);
                return;
            }

            Tools.Shape = kind;
            return;
        }

        Tools.SetMode(ToolValue.GetMode(radio));
    }

    // 形状按钮双击：第二次按下记录标记，Click 抬起时固定形状
    private void ShapeRowPreviewMouseDown(object o, MouseButtonEventArgs e)
    {
        Tools.ShapeDoubleClick = e.ClickCount >= 2;
    }

    private void PasteClick(object o, RoutedEventArgs e)
    {
        Tools.SetStamp(StampAction.Paste, PasteButton.IsChecked == true);
    }

    private void ThicknessValueChanged(object o, EventArgs e)
    {
        Tools.SetThickness(ThicknessSlider.Value);
    }

    // 穿透时点滑动条也回到批注：滑动条自己处理鼠标事件，BarRow 的 ButtonBase.Click 收不到
    private void ThicknessPreviewMouseDown(object o, MouseButtonEventArgs e)
    {
        if (cursorMode)
        {
            ApplyCursorMode(false);
        }
    }

    private void SelectionStyleToggleClick(object o, RoutedEventArgs e)
    {
        var expanded = SelectionStyleToggle.IsChecked == true;
        SelectionStyleToggle.Tag = expanded ? "\uE70D" : "\uE70E";
        SelectionStyleRow.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;

        // 尺寸参与定位：显隐后按新尺寸重新测量并贴合选区
        selectionBorderSize = null;
        RenderSelectionStyle( );
        UpdateSelectionBorderPosition( );
    }

    private void SelectionColorClick(object o, RoutedEventArgs e)
    {
        if (o is not RadioButton { Background: SolidColorBrush brush })
        {
            return;
        }

        Tools.SetSelectedColor(brush.Color);
    }

    private void SelectionThicknessClick(object o, RoutedEventArgs e)
    {
        if (o is RadioButton radio)
        {
            Tools.SetSelectedThickness(ToolValue.GetThickness(radio));
        }
    }
}
