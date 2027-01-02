using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LightBoard;

/// <summary>
/// 颜色条：色块取自 <see cref="ColorPalette"/>，<see cref="Selection"/> 决定改写选中笔画还是画笔
/// </summary>
public partial class ColorBar : UserControl
{
    private readonly List<RadioButton> swatches = [];

    public ColorBar( )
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

    /// <summary>
    /// 点击色块是否作用于选中笔画；false 时作用于画笔
    /// </summary>
    public bool Selection
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            foreach (var radio in swatches)
            {
                radio.GroupName = GroupName;
            }

            Render( );
        }
    }

    public IReadOnlyList<RadioButton> Swatches => swatches;

    // 画笔与选区各成一组，互不影响勾选
    private string GroupName => Selection ? ToolValue.SelectionColorGroup : ToolValue.ColorGroup;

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
                GroupName = GroupName
            };

            radio.Click += ColorClick;
            swatches.Add(radio);
            SwatchRow.Children.Add(radio);
        }
    }

    private void ColorClick(object o, RoutedEventArgs e)
    {
        if (Tools is not { } tools || o is not RadioButton { Background: SolidColorBrush brush })
        {
            return;
        }

        if (Selection)
        {
            tools.SetSelectedColor(brush.Color);
        }
        else
        {
            tools.SetColor(brush.Color);
        }
    }

    private void SessionChanged(object? o, EventArgs e)
    {
        Render( );
    }

    private void Render( )
    {
        Color? color = null;
        if (Active && Tools is { } tools)
        {
            color = Selection ? tools.SelectedColor : tools.IsPen ? tools.Color : null;
        }

        foreach (var radio in swatches)
        {
            radio.IsChecked = color is { } value && ToolValue.Matches(radio, value);
        }
    }
}
