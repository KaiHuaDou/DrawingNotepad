using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LightBoard;

public partial class MainWindow
{
    private static readonly Brush MajorGridBrush = (Application.Current.FindResource("MajorGridBrush") as Brush)!;

    // 底色与单选的唯一映射：编码与解码都查这张表
    private (Underlay Value, RadioButton Radio)[] UnderlayPairs
    => [
        (Underlay.Grid, DefaultUnderlayRadio),
        (Underlay.White, WhiteUnderlayRadio),
        (Underlay.Black, BlackUnderlayRadio),
    ];

    /// <summary>
    /// 底色单选的唯一解码点：画布底衬按这里的结果分派
    /// </summary>
    private Underlay CurrentUnderlay( )
    {
        foreach (var (value, radio) in UnderlayPairs)
        {
            if (radio.IsChecked == true)
            {
                return value;
            }
        }

        return Underlay.Grid;
    }

    /// <summary>
    /// 底色单选的唯一写入口：选中项、画布底衬与工具栏配色一起换
    /// </summary>
    /// <param name="underlay">目标底色</param>
    internal void SetUnderlay(Underlay underlay)
    {
        foreach (var (value, radio) in UnderlayPairs)
        {
            radio.IsChecked = value == underlay;
        }

        ApplyAppearance( );
    }

    // 文档页按白纸衬底显示，图片跟随当前底色
    private void ApplyDocumentUnderlay(string fileName)
    {
        if (!DocumentService.IsImage(fileName))
        {
            SetUnderlay(Underlay.White);
        }
    }

    private static Brush UnderlayBrush(Underlay underlay)
    {
        return underlay switch
        {
            Underlay.White => Brushes.White,
            Underlay.Black => Brushes.Black,
            _ => MajorGridBrush,
        };
    }

    /// <summary>
    /// 笔色与底色同极时换成另一档：纯白底色不留在白笔上，纯黑与网格底色不留在黑笔上
    /// </summary>
    /// <param name="underlay">刚选定的底色</param>
    private void MatchPenToUnderlay(Underlay underlay)
    {
        var light = underlay == Underlay.White;
        var clash = light ? ColorOf(DefaultColorRadio) : ColorOf(BlackColorRadio);
        var contrast = light ? ColorOf(BlackColorRadio) : ColorOf(DefaultColorRadio);

        if (Tools.Color == clash)
        {
            Tools.SetColor(contrast);
        }
    }

    // 色块的 Background 就是笔色来源，这里不另写一份色值
    private static Color ColorOf(RadioButton radio)
    {
        return ((SolidColorBrush) radio.Background).Color;
    }

    private void UnderlayRadioClick(object o, RoutedEventArgs e)
    {
        if (o is not RadioButton { IsChecked: true })
        {
            return;
        }

        ApplyAppearance( );
    }
}
