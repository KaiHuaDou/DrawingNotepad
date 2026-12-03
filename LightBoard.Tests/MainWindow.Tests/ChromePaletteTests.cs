// 对应：LightBoard/MainWindow.Chrome.cs。
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace LightBoard.Tests.Toolbar;

/// <summary>
/// 工具栏配色随底色：纯白底色下图标与文字改用浅色，其余情况取深色值
/// </summary>
[Collection("Toolbar")]
public class ChromePaletteTests
{
    [Fact]
    public void WhiteUnderlay_UsesLightChrome( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var darkForeground = ColorOf((Brush) host.Window.FindResource("ChromeForegroundBrush"));
            var darkSurface = ColorOf((Brush) host.Window.FindResource("ContainerBrush"));
            var darkHover = ColorOf((Brush) host.Window.FindResource("ChromeHoverBrush"));

            ClickUnderlay(host, "纯白");
            host.Window.UpdateLayout( );

            Assert.NotEqual(darkForeground, ForegroundOf(host));
            Assert.NotEqual(darkSurface, ColorOf(host.Window.LeftBorder.Background));
            Assert.NotEqual(darkHover, ColorOf((Brush) host.Window.FindResource("ChromeHoverBrush")));
            Assert.Contains(host.Window.Resources.MergedDictionaries, d => d.Contains("ChromeForegroundBrush"));
        });
    }

    [Fact]
    public void SetUnderlay_White_ChecksOnlyWhite( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );

            host.Window.SetUnderlay(Underlay.White);
            host.Window.UpdateLayout( );

            var chosen = host.RadiosInGroup("UnderlayGroup").Single(r => r.IsChecked == true);

            Assert.Equal("纯白", (chosen.Content as string)?.Trim( ));
            Assert.Equal(Colors.White, ColorOf(host.Canvas.Background));
        });
    }

    [Fact]
    public void GridUnderlay_RestoresDarkChrome( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var dark = ColorOf((Brush) Application.Current.FindResource("ChromeForegroundBrush"));

            ClickUnderlay(host, "纯白");
            ClickUnderlay(host, "网格");
            host.Window.UpdateLayout( );

            Assert.Equal(dark, ForegroundOf(host));
            Assert.DoesNotContain(host.Window.Resources.MergedDictionaries, d => d.Contains("ChromeForegroundBrush"));
        });
    }

    [Fact]
    public void WhiteUnderlay_AppliesToPopup( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );

            ClickUnderlay(host, "纯白");
            host.Window.UpdateLayout( );

            var popup = (Border) host.Window.BackgroundPopup.Child;
            var mainBrush = (Brush) host.Window.FindResource("ChromeForegroundBrush");
            var popupBrush = (Brush) popup.FindResource("ChromeForegroundBrush");

            Assert.Same(mainBrush, popupBrush);
            Assert.Equal(
                ColorOf((Brush) popup.FindResource("PopupSurfaceBrush")),
                ColorOf(popup.Background));
        });
    }

    private static Color ForegroundOf(MainWindowHost host)
    {
        return ColorOf(host.Window.EraseAreaRadio.Foreground);
    }

    // 渐变取首段：两套配色的明暗差在每一段上都成立
    private static Color ColorOf(Brush brush)
    {
        return brush is GradientBrush gradient ? gradient.GradientStops[0].Color : ((SolidColorBrush) brush).Color;
    }

    // 与真实点击同序：组内互斥取消其余项，再置为选中，最后触发 Click
    private static void ClickUnderlay(MainWindowHost host, string content)
    {
        var radio = host.RadiosInGroup("UnderlayGroup").Single(r => (r.Content as string)?.Trim( ) == content);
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
}
