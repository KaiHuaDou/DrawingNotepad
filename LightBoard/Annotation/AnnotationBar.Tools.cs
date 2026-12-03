using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using InkCanvasNext;

namespace LightBoard;

// 工具条与选区工具条的视图接线：点击翻译成 ToolSession 的调用，会话状态渲染回控件
public partial class AnnotationBar
{
    private ToolSession Tools { get; }

    private void RenderTools( )
    {
        var tool = Tools;

        HighlighterToggle.IsChecked = tool.IsHighlighter;
        CloneButton.IsChecked = tool.Stamp == StampAction.Clone;
        PasteButton.IsChecked = tool.Stamp == StampAction.Paste;
        EraseAreaRadio.IsChecked = tool.Mode == InkCanvasNextMode.EraseArea;
        EraseStrokeRadio.IsChecked = tool.Mode == InkCanvasNextMode.EraseStroke;
        SelectRadio.IsChecked = tool.Mode == InkCanvasNextMode.Select;
        LineRadio.IsChecked = tool.Mode == InkCanvasNextMode.Line;
        CircleRadio.IsChecked = tool.Mode == InkCanvasNextMode.Circle;

        foreach (var radio in BarBody.Children.OfType<RadioButton>( ).Where(r => r.GroupName == ToolValue.ColorGroup))
        {
            radio.IsChecked = tool.IsPen && ToolValue.Matches(radio, tool.Color);
        }

        foreach (var radio in BarRow.Children.OfType<RadioButton>( ).Where(r => r.GroupName == ToolValue.ThicknessGroup))
        {
            radio.IsChecked = tool.IsPen && ToolValue.Matches(radio, tool.Thickness);
        }

        RenderSelectionStyle( );
    }

    // 勾选反映选中笔画的共同颜色与粗细；混色或没有对应档位时全不勾
    private void RenderSelectionStyle( )
    {
        var color = Tools.SelectedColor;
        var thickness = Tools.SelectedThickness;

        foreach (var radio in SelectionStyleRow.Children.OfType<RadioButton>( ))
        {
            radio.IsChecked = radio.GroupName == ToolValue.SelectionColorGroup
                ? color is { } value && ToolValue.Matches(radio, value)
                : thickness is { } width && ToolValue.Matches(radio, width);
        }
    }

    private void HighlighterBoxClicked(object o, RoutedEventArgs e)
    {
        var on = HighlighterToggle.IsChecked == true;
        if (on)
        {
            LeavePassThrough( );
        }

        Tools.SetHighlighter(on);
    }

    private void CloneClick(object o, RoutedEventArgs e)
    {
        var on = CloneButton.IsChecked == true;
        if (on)
        {
            LeavePassThrough( );
        }

        Tools.SetStamp(StampAction.Clone, on);
    }

    private void ColorRadioChecked(object o, RoutedEventArgs e)
    {
        if (o is not RadioButton { Background: SolidColorBrush brush })
        {
            return;
        }

        LeavePassThrough( );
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

        LeavePassThrough( );
        Tools.SetMode(ToolValue.GetMode(radio));
    }

    private void PasteClick(object o, RoutedEventArgs e)
    {
        var on = PasteButton.IsChecked == true;
        if (on)
        {
            LeavePassThrough( );
        }

        Tools.SetStamp(StampAction.Paste, on);
    }

    private void ThicknessRadioClick(object o, RoutedEventArgs e)
    {
        if (o is not RadioButton radio)
        {
            return;
        }

        LeavePassThrough( );
        Tools.SetThickness(ToolValue.GetThickness(radio));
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

    // 换工具即开始批注：穿透只在拨开关时打开
    private void LeavePassThrough( )
    {
        if (cursorMode)
        {
            ApplyCursorMode(false);
        }
    }
}
