using System;
using System.IO;
using System.Windows.Ink;
using System.Windows.Interop;

namespace LightBoard;

/// <summary>
/// 屏幕批注：进入时隐藏主窗口，在它所在的显示器上铺开批注栏；退出时还原。
/// 墨迹随本实例留存，退出程序时另存一份到数据目录的 screen 文件夹
/// </summary>
internal static class ScreenAnnotation
{
    private static MainWindow? board;
    private static StrokeCollection? ink;

    /// <summary>
    /// 进入屏幕批注：隐藏主窗口，在它所在的显示器上铺开批注栏，带上本实例上一次的墨迹。
    /// 已在屏幕批注或批注栏正被放映批注占用时返回 false
    /// </summary>
    public static bool Enter(MainWindow window)
    {
        if (board is not null || AnnotationBar.Current is { Mode: AnnotationBarMode.SlideShow })
        {
            return false;
        }

        board = window;

        var bar = AnnotationBar.Open(AnnotationBarMode.Screen);
        bar.ExitRequested += (_, _) => bar.Close( );
        bar.Closed += (_, _) => Leave(bar);

        // 显示器按主窗口所在的那台算，隐藏之后再问就取不到了
        var handle = new WindowInteropHelper(window).Handle;
        window.Hide( );
        bar.Fill(handle);

        if (ink is not null)
        {
            // 画布尺寸要按铺开后的窗口算，墨迹才不会撑大画布
            bar.UpdateLayout( );
            bar.Strokes = ink;
        }

        return true;
    }

    /// <summary>
    /// 退出屏幕批注并还原主窗口；没在屏幕批注时忽略
    /// </summary>
    public static void Exit( )
    {
        if (AnnotationBar.Current is { Mode: AnnotationBarMode.Screen } bar)
        {
            bar.Close( );
        }
    }

    /// <summary>
    /// 把本实例的屏幕批注存到数据目录的 screen 文件夹，文件名取保存时间；没有墨迹时忽略
    /// </summary>
    public static void Save( )
    {
        var current = ink;
        if (current is null || current.Count == 0)
        {
            return;
        }

        var path = Path.Join(App.DataPath, "screen", $"{DateTime.Now:yyyyMMdd-HHmmss}.isf");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        using var stream = File.Create(path);
        current.Save(stream);
    }

    // 批注栏关闭的唯一出口：墨迹在 Closing 里已换算回窗口坐标。
    // 主窗口已在关闭时不显示回来
    private static void Leave(AnnotationBar bar)
    {
        ink = bar.Strokes;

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
