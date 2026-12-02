// 对应：LightBoard/MainWindow.Chrome.cs。
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace LightBoard.Tests.Toolbar;

/// <summary>
/// 底色单选与屏幕批注的联动：选中项必须留在用户点的那一项上，翻页后不回退
/// </summary>
[Collection("Toolbar")]
public class BackgroundSwitchTests
{
    [Fact]
    public void UnderlayRadio_BetweenPages_KeepsLastChoice( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var white = UnderlayRadio(host, "纯白");
            var black = UnderlayRadio(host, "纯黑");

            ClickRadio(host, white);
            ClickRadio(host, black);

            Assert.True(black.IsChecked);
            Assert.False(white.IsChecked);
            Assert.Same(Brushes.Black, host.Canvas.Background);

            BoardState.NewPage( );

            Assert.True(black.IsChecked);
            Assert.False(white.IsChecked);
            Assert.Same(Brushes.Black, host.Canvas.Background);
        });
    }

    [Fact]
    public void ScreenAnnotation_EnablesTransparentCanvas_GridRestores( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );

            ClickMenuItem(host.Window.ScreenAnnotationMenuItem, true);

            Assert.Same(Brushes.Transparent, host.Canvas.Background);
            Assert.True(host.Window.Topmost);
            Assert.Equal(Visibility.Visible, host.Window.ScreenAnnotationToggle.Visibility);

            ClickMenuItem(host.Window.ScreenAnnotationMenuItem, false);

            Assert.False(host.Window.Topmost);
            Assert.Equal(Visibility.Collapsed, host.Window.ScreenAnnotationToggle.Visibility);
            Assert.Same(host.Window.FindResource("MajorGridBrush"), host.Canvas.Background);
        });
    }

    [Fact]
    public void ScreenAnnotation_DisablesUnderlayRadios( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var radios = host.RadiosInGroup("UnderlayGroup").ToArray( );

            ClickMenuItem(host.Window.ScreenAnnotationMenuItem, true);

            Assert.All(radios, r => Assert.False(r.IsEnabled));

            ClickMenuItem(host.Window.ScreenAnnotationMenuItem, false);

            Assert.All(radios, r => Assert.True(r.IsEnabled));
        });
    }

    [Fact]
    public void UnderlayRadio_WhileAnnotating_KeepsCanvasTransparent( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var white = UnderlayRadio(host, "纯白");

            ClickMenuItem(host.Window.ScreenAnnotationMenuItem, true);

            // 屏幕批注时底色单选已置灰，直接触发处理器时画布仍保持透明
            white.IsChecked = true;
            white.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, white));

            Assert.Same(Brushes.Transparent, host.Canvas.Background);
        });
    }

    [Fact]
    public void ScreenAnnotationMenuItem_TracksWindowState( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );

            Assert.False(host.Window.ScreenAnnotationMenuItem.IsChecked);

            ClickMenuItem(host.Window.ScreenAnnotationMenuItem, true);

            Assert.True(host.Window.ScreenAnnotationMenuItem.IsChecked);
            Assert.True(host.Window.Topmost);
        });
    }

    [Fact]
    public void ScreenAnnotation_On_EnablesPassThrough( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );

            ClickMenuItem(host.Window.ScreenAnnotationMenuItem, true);

            Assert.True(host.Window.ScreenAnnotationToggle.IsChecked);
            Assert.Equal(Visibility.Visible, host.Window.ScreenAnnotationToggle.Visibility);

            // 穿透关掉后再进出屏幕批注，仍会自动打开
            ClickToggle(host.Window.ScreenAnnotationToggle, false);
            Assert.False(host.Window.ScreenAnnotationToggle.IsChecked);

            ClickMenuItem(host.Window.ScreenAnnotationMenuItem, false);
            ClickMenuItem(host.Window.ScreenAnnotationMenuItem, true);

            Assert.True(host.Window.ScreenAnnotationToggle.IsChecked);
        });
    }

    [Fact]
    public void ScreenAnnotation_Off_ClearsPassThrough( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );

            ClickMenuItem(host.Window.ScreenAnnotationMenuItem, true);
            ClickToggle(host.Window.ScreenAnnotationToggle, true);
            Assert.True(host.Window.ScreenAnnotationToggle.IsChecked);

            ClickMenuItem(host.Window.ScreenAnnotationMenuItem, false);

            Assert.False(host.Window.ScreenAnnotationToggle.IsChecked);
            Assert.Equal(Visibility.Collapsed, host.Window.ScreenAnnotationToggle.Visibility);
        });
    }

    [Fact]
    public void ScreenAnnotationToggle_WhileAnnotating_KeepsTransparent( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );

            ClickMenuItem(host.Window.ScreenAnnotationMenuItem, true);
            ClickToggle(host.Window.ScreenAnnotationToggle, true);

            Assert.True(host.Window.ScreenAnnotationToggle.IsChecked);
            Assert.Same(Brushes.Transparent, host.Canvas.Background);
            Assert.True(host.Window.Topmost);
            Assert.Equal(Visibility.Visible, host.Window.ScreenAnnotationToggle.Visibility);
        });
    }

    private static RadioButton UnderlayRadio(MainWindowHost host, string content)
    {
        return host.RadiosInGroup("UnderlayGroup").Single(r => (r.Content as string)?.Trim( ) == content);
    }

    // 与真实点击同序：组内互斥取消其余项，再置为选中，最后触发 Click
    private static void ClickRadio(MainWindowHost host, RadioButton radio)
    {
        foreach (var sibling in host.RadiosInGroup(radio.GroupName))
        {
            if (!ReferenceEquals(sibling, radio))
            {
                sibling.IsChecked = false;
            }
        }

        radio.IsChecked = true;
        radio.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, radio));
    }

    // 勾选项的 Click 在 IsChecked 改好之后才触发，顺序与真实点击一致
    private static void ClickMenuItem(MenuItem item, bool isChecked)
    {
        item.IsChecked = isChecked;
        item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, item));
    }

    private static void ClickToggle(ToggleButton toggle, bool isChecked)
    {
        toggle.IsChecked = isChecked;
        toggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, toggle));
    }
}
