using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using InkCanvasNext;

namespace LightBoard;

/// <summary>
/// 选区颜色条：颜色取自 <see cref="ColorPalette"/>，点击改写选中笔画颜色
/// </summary>
public partial class SelectionColorBar : UserControl
{
    private readonly List<RadioButton> swatches = [];

    public SelectionColorBar( )
    {
        InitializeComponent( );
        BuildSwatches( );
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
    /// 颜色条是否可用；批注栏穿透时为 false，全部不勾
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

    public IReadOnlyList<RadioButton> Swatches => swatches;

    /// <summary>
    /// 按颜色取色块
    /// </summary>
    public RadioButton? RadioOf(Color color)
    {
        return swatches.FirstOrDefault(radio => ToolValue.Matches(radio, color));
    }

    private void BuildSwatches( )
    {
        foreach (var color in ColorPalette.All)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze( );

            var radio = new RadioButton
            {
                Style = (Style) FindResource("ColorRadioStyle"),
                Background = brush,
                Foreground = ColorPalette.CheckBrush(color),
                GroupName = ToolValue.SelectionColorGroup
            };

            radio.Click += ColorClick;
            swatches.Add(radio);
            SwatchRow.Children.Add(radio);
        }
    }

    private void ColorClick(object o, RoutedEventArgs e)
    {
        if (Tools is not null && o is RadioButton { Background: SolidColorBrush brush })
        {
            Tools.SetSelectedColor(brush.Color);
        }
    }

    private void SessionChanged(object? o, EventArgs e)
    {
        Render( );
    }

    private void Render( )
    {
        var color = Active ? Tools?.SelectedColor : null;

        foreach (var radio in swatches)
        {
            radio.IsChecked = color is { } value && ToolValue.Matches(radio, value);
        }
    }
}
