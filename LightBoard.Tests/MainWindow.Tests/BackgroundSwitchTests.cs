// 对应：LightBoard/MainWindow.Chrome.cs。
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace LightBoard.Tests.Toolbar;

/// <summary>
/// 底色单选：选中项必须留在用户点的那一项上，翻页后不回退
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
    public void UnderlayWhite_OnWhitePen_SwitchesToBlackPen( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var white = host.Window.PenColorBar.RadioOf(ColorPalette.White)!;
            var black = host.Window.PenColorBar.RadioOf(ColorPalette.Black)!;
            Assert.Equal(MainWindowHost.ColorOf(white), PenColor(host));

            ClickRadio(host, UnderlayRadio(host, "纯白"));

            Assert.Equal(MainWindowHost.ColorOf(black), PenColor(host));
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void UnderlayBlack_OnBlackPen_SwitchesToWhitePen( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var black = host.Window.PenColorBar.RadioOf(ColorPalette.Black)!;
            var white = host.Window.PenColorBar.RadioOf(ColorPalette.White)!;
            ToolDriver.ClickRadio(host, black);
            Assert.Equal(MainWindowHost.ColorOf(black), PenColor(host));

            ClickRadio(host, UnderlayRadio(host, "纯黑"));

            Assert.Equal(MainWindowHost.ColorOf(white), PenColor(host));
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void UnderlayWhite_OnOtherPen_KeepsColor( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var white = host.Window.PenColorBar.RadioOf(ColorPalette.White)!;
            var black = host.Window.PenColorBar.RadioOf(ColorPalette.Black)!;
            var color = host.ColorRadios.First(r => r.IsChecked != true
                && !ReferenceEquals(r, white)
                && !ReferenceEquals(r, black));
            ToolDriver.ClickRadio(host, color);

            ClickRadio(host, UnderlayRadio(host, "纯白"));

            Assert.Equal(MainWindowHost.ColorOf(color), PenColor(host));
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    private static Color PenColor(MainWindowHost host)
    {
        return host.Canvas.DrawingAttributes.DrawingAttributes.Color;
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
}
