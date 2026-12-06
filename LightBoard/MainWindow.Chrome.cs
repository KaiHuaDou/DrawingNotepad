using System;
using System.Windows;
using System.Windows.Controls;

namespace LightBoard;

public partial class MainWindow
{
    private ResourceDictionary? chromeLight;

    /// <summary>
    /// 外观应用：画布底色、工具栏配色与页面缩略图
    /// </summary>
    private void ApplyAppearance( )
    {
        var underlay = CurrentUnderlay( );
        BoardState.Underlay = underlay;

        MatchPenToUnderlay(underlay);

        ApplyChromePalette(underlay == Underlay.White);

        CanvasNext.Background = UnderlayBrush(underlay);

        SyncChrome( );

        // 缩略图按底色重画
        foreach (var page in BoardState.Pages)
        {
            page.InvalidatePreview( );
        }
    }

    /// <summary>
    /// 工具栏配色：纯白底色下换上浅色字典，其余情况移除它，取 ChromeDark.xaml 的 Aero Dark 值
    /// </summary>
    private void ApplyChromePalette(bool light)
    {
        if (light)
        {
            chromeLight ??= new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/LightBoard;component/ChromeLight.xaml")
            };
            if (!Resources.MergedDictionaries.Contains(chromeLight))
            {
                Resources.MergedDictionaries.Add(chromeLight);
            }
        }
        else if (chromeLight is not null)
        {
            Resources.MergedDictionaries.Remove(chromeLight);
        }
    }

    // 窗口 chrome 的唯一写入口：计时与三块边框的底色
    private void SyncChrome( )
    {
        var panel = AllPageToggle.IsChecked == true;

        TimeText.Visibility = panel ? Visibility.Collapsed : Visibility.Visible;

        // 底色取资源引用而不是画刷实例，配色字典换下来时边框跟着变；中栏底色在各分段容器上
        LeftBorder.SetResourceReference(Border.BackgroundProperty, "ContainerBrush");
        RightBorder.SetResourceReference(Border.BackgroundProperty, panel ? "ContainerBrushSolid" : "ContainerBrush");
    }
}
