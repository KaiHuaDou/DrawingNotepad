using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Media;

namespace LightBoard;

// 选区工具条第二行：展开开关与选中笔画的颜色、粗细
public partial class MainWindow
{
    private const string SelectionColorGroup = "SelectionColorGroup";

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

        CanvasNext.SetSelectedColor(brush.Color);
    }

    private void SelectionThicknessClick(object o, RoutedEventArgs e)
    {
        if (o is not RadioButton radio)
        {
            return;
        }

        CanvasNext.SetSelectedThickness(radio.MinWidth);
    }

    /// <summary>
    /// 勾选反映选中笔画的共同颜色与粗细；混色或没有对应档位时全不勾
    /// </summary>
    private void SyncSelectionStyle( )
    {
        var strokes = CanvasNext.SelectedStrokes;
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
}
