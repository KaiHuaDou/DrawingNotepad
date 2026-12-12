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

        foreach (var radio in ColorRow.Children.OfType<RadioButton>( ).Where(r => r.GroupName == ToolValue.ColorGroup))
        {
            radio.IsChecked = active && tool.IsPen && ToolValue.Matches(radio, tool.Color);
        }

        ThicknessSlider.Value = tool.Thickness;
        ThicknessSlider.Selected = active && tool.IsPen;

        RenderSelectionStyle( );
    }

    // 粗细由滑动条标出；颜色由 SelectionColorBar 自行渲染
    private void RenderSelectionStyle( )
    {
        var thickness = Tools.SelectedThickness;

        if (thickness is { } width)
        {
            SelectionThicknessSlider.Value = width;
        }

        SelectionThicknessSlider.Selected = !cursorMode && thickness is not null;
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
        if (o is RadioButton radio)
        {
            Tools.SetMode(ToolValue.GetMode(radio));
        }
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

    private void SelectionThicknessValueChanged(object o, EventArgs e)
    {
        Tools.SetSelectedThickness(SelectionThicknessSlider.Value);
    }
}
