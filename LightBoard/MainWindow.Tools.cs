using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using InkCanvasNext;

namespace LightBoard;

// 工具条与选区工具条的视图层：点击翻译成 ToolSession 的调用，会话状态渲染回控件
public partial class MainWindow
{
    internal ToolSession Tools { get; }

    private void RenderTools( )
    {
        HighlighterToggle.IsChecked = Tools.IsHighlighter;
        LaserPenToggle.IsChecked = Tools.Laser;
        CloneButton.IsChecked = Tools.Stamp == StampAction.Clone;
        PasteButton.IsChecked = Tools.Stamp == StampAction.Paste;
        EraseAreaRadio.IsChecked = Tools.Mode == InkCanvasNextMode.EraseArea;
        EraseStrokeRadio.IsChecked = Tools.Mode == InkCanvasNextMode.EraseStroke;
        SelectRadio.IsChecked = Tools.Mode == InkCanvasNextMode.Select;
        LineRadio.IsChecked = Tools.Mode == InkCanvasNextMode.Line;
        CircleRadio.IsChecked = Tools.Mode == InkCanvasNextMode.Circle;

        foreach (var radio in ColorRow.Children.OfType<RadioButton>( ).Where(r => r.GroupName == ToolValue.ColorGroup))
        {
            radio.IsChecked = Tools.IsPen && ToolValue.Matches(radio, Tools.Color);
        }

        foreach (var radio in ThicknessRadioRow.Children.OfType<RadioButton>( ).Where(r => r.GroupName == ToolValue.ThicknessGroup))
        {
            radio.IsChecked = Tools.IsPen && ToolValue.Matches(radio, Tools.Thickness);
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
        if (o is RadioButton { Background: SolidColorBrush brush })
        {
            Tools.SetColor(brush.Color);
        }
    }

    private void EraseAll(object o, RoutedEventArgs e)
    {
        Tools.Clear( );
    }

    // 工具（擦除/选择）与形状（线/圆）是同一排他单选组（EditGroup）：
    // 点选即激活；再点当前已激活的选项回退到画笔
    private void ModeRadioChecked(object o, RoutedEventArgs e)
    {
        if (o is RadioButton radio)
        {
            Tools.SetMode(ToolValue.GetMode(radio));
        }
    }

    private void PasteClick(object o, RoutedEventArgs e)
    {
        Tools.SetStamp(StampAction.Paste, PasteButton.IsChecked == true);
    }

    private void ThicknessRadioClick(object o, RoutedEventArgs e)
    {
        if (o is RadioButton radio)
        {
            Tools.SetThickness(ToolValue.GetThickness(radio));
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
