// 对应：LightBoard/MainWindow.Toolbar.cs。
using System.Windows;

namespace LightBoard.Tests.Toolbar;

[Collection("Toolbar")]
public class ToolbarEraseStrokeVisibilityTests
{
    [Fact]
    public void EraseStrokeVisibilityResource_HidesButtonAndFollowingSeparator( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var resources = Application.Current.Resources;
            try
            {
                resources["EraseStrokeButtonVisibility"] = Visibility.Collapsed;

                Assert.Equal(Visibility.Collapsed, host.Window.EraseStrokeRadio.Visibility);
                Assert.Equal(Visibility.Collapsed, host.Window.EraseStrokeSeparator.Visibility);

                resources["EraseStrokeButtonVisibility"] = Visibility.Visible;

                Assert.Equal(Visibility.Visible, host.Window.EraseStrokeRadio.Visibility);
                Assert.Equal(Visibility.Visible, host.Window.EraseStrokeSeparator.Visibility);
            }
            finally
            {
                resources["EraseStrokeButtonVisibility"] = Visibility.Visible;
            }
        });
    }
}
