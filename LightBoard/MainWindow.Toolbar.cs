using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace LightBoard;

public partial class MainWindow
{
    private const double ToolIconSizeWithLabel = 26;
    private const double ToolIconSizeWithoutLabel = 30;

    private double toolbarScale = LightBoardSettings.ToolbarScaleDefault;
    private bool helpLabelForced;

    private void ApplyToolbarScale( )
    {
        toolbarScale = SettingsStore.Current.EffectiveToolbarScale;
        SelectionToolbar.Scale = toolbarScale;
        if (toolbarScale == 1)
        {
            return;
        }

        var transform = new ScaleTransform(toolbarScale, toolbarScale);
        transform.Freeze( );

        LeftBorder.LayoutTransform = transform;
        CenterBorder.LayoutTransform = transform;
        RightBorder.LayoutTransform = transform;
    }

    /// <summary>
    /// 工具按钮文字显隐与图标字号：覆盖应用级资源，主窗口与屏幕批注栏的按钮模板一起刷新
    /// </summary>
    private void ApplyToolLabelVisibility( )
    {
        var showLabel = helpLabelForced || SettingsStore.Current.EffectiveShowToolLabel;
        var resources = Application.Current.Resources;
        resources["ToolLabelVisibility"] = showLabel ? Visibility.Visible : Visibility.Collapsed;
        resources["ToolIconSize"] = showLabel ? ToolIconSizeWithLabel : ToolIconSizeWithoutLabel;
    }

    private static void ApplyEraseStrokeButtonVisibility( )
    {
        Application.Current.Resources["EraseStrokeButtonVisibility"] = SettingsStore.Current.EffectiveShowEraseStrokeButton
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    /// <summary>
    /// 帮助模式强制打开按钮标签，关闭帮助后按用户设置还原
    /// </summary>
    private void ForceToolLabels(bool on)
    {
        helpLabelForced = on;
        ApplyToolLabelVisibility( );
    }

    private void CollapseExpandClick(object o, RoutedEventArgs e)
    {
        var flag = CollapseExpandButton.IsChecked == true;
        CollapseExpandButton.Tag = flag ? "\uF2B7" : "\uF2A4";

        if (flag && AllPageToggle.IsChecked == true)
        {
            AllPageToggle.IsChecked = false;
            ApplyPagePanel(false);
        }

        // 折叠后屏幕上保留折叠与上页按钮区(含两侧内衬),其余推到屏幕外;
        // 位移按折叠后的布局宽计算,与收起动画并行时终点才对准保留区
        var chrome = RightBorder.Padding.Left * 2 + RightBorder.BorderThickness.Left * 2;
        var keptWidth = RightBorder.Padding.Left + RightBorder.BorderThickness.Left
            + CollapseExpandButton.Margin.Left + CollapseExpandButton.ActualWidth
            + PrevPageButton.Margin.Left + PrevPageButton.ActualWidth
            + RightBorder.Padding.Right + RightBorder.BorderThickness.Right;
        // 三个目标值取自本地空间（工具栏被 LayoutTransform 放大前的尺寸），位移本身按屏幕像素生效
        // From 取 Transform 当前值:快速连点时上一动画仍在 Hold,读端点值会造成跳变
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var animationLeft = new DoubleAnimation
        {
            From = LeftTransform.X,
            To = flag ? -LeftBorder.ActualWidth * toolbarScale : 0,
            Duration = TimeSpan.FromSeconds(0.1),
            EasingFunction = ease
        };
        var animationCenter = new DoubleAnimation
        {
            From = CenterTransform.Y,
            To = flag ? CenterBorder.ActualHeight * toolbarScale : 0,
            Duration = TimeSpan.FromSeconds(0.1),
            EasingFunction = ease
        };
        var animationRight = new DoubleAnimation
        {
            From = RightTransform.X,
            To = flag ? (PageButtonsRow.ActualWidth + chrome - keptWidth) * toolbarScale : 0,
            Duration = TimeSpan.FromSeconds(0.1),
            EasingFunction = ease
        };
        // 展台工具栏钉在左侧工具栏上方，随折叠位移一起滑出屏幕
        var animationCameraBar = new DoubleAnimation
        {
            From = CameraBarTransform.X,
            To = flag ? -(CameraBar.ActualWidth + CameraBar.Margin.Left) : 0,
            Duration = TimeSpan.FromSeconds(0.1),
            EasingFunction = ease
        };

        LeftTransform.BeginAnimation(TranslateTransform.XProperty, animationLeft);
        CenterTransform.BeginAnimation(TranslateTransform.YProperty, animationCenter);
        RightTransform.BeginAnimation(TranslateTransform.XProperty, animationRight);
        CameraBarTransform.BeginAnimation(TranslateTransform.XProperty, animationCameraBar);
    }

    private void MoreToggleClick(object o, RoutedEventArgs e)
    {
        ApplyMoreToggle(MoreToggle.IsChecked == true);
    }

    private void ApplyMoreToggle(bool expanded)
    {
        MoreToggle.IsChecked = expanded;
        MoreToggle.Tag = expanded ? "\uF2A4" : "\uF2B7";

        var heightAnimation = new DoubleAnimation
        {
            From = CenterBorder.ActualHeight,
            To = expanded ? CenterBorder.ActualHeight * 2 : CenterBorder.ActualHeight / 2,
            Duration = TimeSpan.FromSeconds(0.1),
            EasingFunction = new CubicEase( ) { EasingMode = expanded ? EasingMode.EaseIn : EasingMode.EaseOut }
        };

        CenterBorder.BeginAnimation(HeightProperty, heightAnimation);
    }

    /// <summary>
    /// 底侧边缘提示按钮的让位：工具栏高度是本地尺寸，屏幕高度要乘倍率
    /// </summary>
    internal static double EdgeHintGap(double barHeight, double barMarginBottom, double scale)
    {
        return barHeight * scale + barMarginBottom + 9;
    }
}
