using System.Windows;
using System.Windows.Interop;

namespace LightBoard;

/// <summary>
/// 屏幕批注：进入时隐藏主窗口，在它所在的显示器上铺开批注栏；退出时还原。
/// 批注只存在批注栏里，不进入板
/// </summary>
internal static class ScreenAnnotation
{
    private static AnnotationBar? bar;
    private static MainWindow? board;

    /// <summary>
    /// 进入或退出屏幕批注
    /// </summary>
    public static void SetEnabled(MainWindow window, bool enabled)
    {
        if (!enabled)
        {
            bar?.Close( );
            return;
        }

        if (bar is not null)
        {
            return;
        }

        board = window;

        var current = new AnnotationBar(AnnotationBarMode.Screen);
        current.ExitRequested += (_, _) => current.Close( );
        current.Closed += (_, _) => Leave( );
        bar = current;

        // 显示器按主窗口所在的那台算，隐藏之后再问就取不到了
        var handle = new WindowInteropHelper(window).Handle;
        window.Hide( );
        current.Show( );
        current.Fill(handle);
    }

    // 批注栏关闭的唯一出口：主窗口自己正在关闭时不再显示回来
    private static void Leave( )
    {
        bar = null;

        var window = board;
        board = null;

        if (window?.IsLoaded != true)
        {
            return;
        }

        window.ScreenAnnotationMenuItem.IsChecked = false;
        window.Show( );
    }
}
