using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

using LightBoard.External;

namespace LightBoard;

public partial class MainWindow
{
    private const int PassThroughHotkeyId = 0x4C42;

    private ResourceDictionary? chromeLight;
    private bool annotating;
    private bool passThrough;

    /// <summary>
    /// 外观应用：画布底色、工具栏配色、屏幕批注与鼠标穿透的窗口行为
    /// </summary>
    private void ApplyAppearance( )
    {
        var annotation = ScreenAnnotationMenuItem.IsChecked;
        var entering = annotation && !annotating;
        annotating = annotation;

        // 进入屏幕批注默认让鼠标落到桌面，退出时一并撤掉
        if (entering)
        {
            ScreenAnnotationToggle.IsChecked = true;
        }
        else if (!annotation)
        {
            ScreenAnnotationToggle.IsChecked = false;
        }

        var underlay = CurrentUnderlay( );
        BoardState.Underlay = underlay;

        // 屏幕批注时工具栏压在任意桌面上，图标保持浅色
        ApplyChromePalette(underlay == Underlay.White && !annotation);

        CanvasNext.Background = annotation ? Brushes.Transparent : UnderlayBrush(underlay);
        Topmost = annotation;

        // 屏幕批注时画布不画底衬，底色单选没有意义
        DefaultUnderlayRadio.IsEnabled = !annotation;
        WhiteUnderlayRadio.IsEnabled = !annotation;
        BlackUnderlayRadio.IsEnabled = !annotation;

        SyncChrome( );
        ApplyPassThrough(annotation && ScreenAnnotationToggle.IsChecked == true);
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

    // 窗口 chrome 的唯一写入口：计时、切换按钮、屏幕批注按钮与三块边框的显隐与底色
    private void SyncChrome( )
    {
        var annotation = ScreenAnnotationMenuItem.IsChecked;
        var panel = AllPageToggle.IsChecked == true;

        TimeText.Visibility = annotation || panel ? Visibility.Collapsed : Visibility.Visible;
        SwitchOutButton.Visibility = annotation ? Visibility.Collapsed : Visibility.Visible;
        BackgroundButton.Visibility = annotation ? Visibility.Collapsed : Visibility.Visible;
        ScreenAnnotationToggle.Visibility = annotation ? Visibility.Visible : Visibility.Collapsed;

        // 底色取资源引用而不是画刷实例，配色字典换下来时三块边框跟着变
        var surface = annotation ? "ContainerBrushSolid" : "ContainerBrush";
        LeftBorder.SetResourceReference(Border.BackgroundProperty, surface);
        CenterBorder.SetResourceReference(Border.BackgroundProperty, surface);
        RightBorder.SetResourceReference(Border.BackgroundProperty, annotation || panel ? "ContainerBrushSolid" : "ContainerBrush");
    }

    // 鼠标穿透的唯一写点：窗口形状与全局热键
    private void ApplyPassThrough(bool enabled)
    {
        if (enabled == passThrough)
        {
            return;
        }

        passThrough = enabled;

        var hwnd = new WindowInteropHelper(this).Handle;

        if (enabled)
        {
            // 窗口即将只剩工具栏，悬停态与展开的弹层不会自己收回去
            CanvasNext.ResetTouchState( );
            MoreToggle.IsChecked = false;
            MoreButton.IsChecked = false;
            BackgroundButton.IsChecked = false;
            MenuButton.IsChecked = false;
            UpdateWindowRegion( );
        }
        else
        {
            NativeMethods.ClearWindowRegion(hwnd);
        }

        NativeMethods.SetPassThroughHotkey(hwnd, PassThroughHotkeyId, enabled);
        UpdateEdgeHintButtons( );
    }

    // 穿透时窗口只保留工具栏，画布与墨迹随区域一起消失
    private void UpdateWindowRegion( )
    {
        if (!passThrough)
        {
            return;
        }

        var hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.SetWindowRegion(hwnd, ChromeRects( ), VisualTreeHelper.GetDpi(this));
    }

    private List<Rect> ChromeRects( )
    {
        var rects = new List<Rect>(8);
        AddChromeRect(LeftBorder, rects);
        AddChromeRect(CenterBorder, rects);
        AddChromeRect(RightBorder, rects);
        AddChromeRect(SelectionBorder, rects);
        AddChromeRect(LoadingBorder, rects);
        AddChromeRect(CameraBar, rects);
        return rects;
    }

    private void AddChromeRect(FrameworkElement element, List<Rect> rects)
    {
        if (!element.IsVisible || element.ActualWidth <= 0 || element.ActualHeight <= 0)
        {
            return;
        }

        rects.Add(element.TransformToAncestor(this).TransformBounds(new Rect(element.RenderSize)));
    }

    private void ScreenAnnotationMenuItemClick(object o, RoutedEventArgs e)
    {
        ApplyAppearance( );
    }

    private void ScreenAnnotationToggleClick(object o, RoutedEventArgs e)
    {
        ApplyAppearance( );
    }
}
