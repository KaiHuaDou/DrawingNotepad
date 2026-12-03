using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;

using InkCanvasNext;

using LightBoard.External;

namespace LightBoard;

/// <summary>
/// 批注栏的用途：屏幕批注铺满整台显示器，放映批注钉在放映窗口上
/// </summary>
public enum AnnotationBarMode
{
    Screen,
    SlideShow
}

/// <summary>
/// 批注层：玻璃透明、置顶，画布只承载本次批注；工具条与主窗口中栏一致
/// </summary>
public partial class AnnotationBar : Window
{
    private readonly InkCanvasNext.InkCanvasNext Ink;
    private readonly bool pager;
    private bool cursorMode;

    public AnnotationBar(AnnotationBarMode mode)
    {
        InitializeComponent( );

        pager = mode == AnnotationBarMode.SlideShow;
        Title = pager ? "放映批注" : "屏幕批注";
        Pager.Visibility = pager ? Visibility.Visible : Visibility.Collapsed;

        // 屏幕批注只剩这一个窗口，进入即接管键盘；放映批注不抢 PowerPoint 的焦点
        ShowActivated = !pager;

        // 玻璃透明依赖 DWM 合成；合成关闭时退回分层窗口，接受软件渲染
        if (!NativeMethods.IsCompositionEnabled( ))
        {
            WindowChrome.SetWindowChrome(this, null);
            AllowsTransparency = true;
        }

        // 画布要跟随设置里的手势、橡皮与历史选项，构造放在代码里
        Ink = new InkCanvasNext.InkCanvasNext(new Size(0, 0), new Point(0, 0), SettingsStore.Current.CreateCanvasOptions( ))
        {
            Background = Brushes.Transparent
        };
        RootGrid.Children.Insert(0, Ink);

        Ink.SelectionChanged += CanvasNextSelectionChanged;
        Ink.StrokesChanged += CanvasNextStrokesChanged;
        Ink.ViewOrSelectionChanged += (_, _) => UpdateSelectionBorderPosition( );
        Ink.SizeChanged += (_, _) => SyncCanvasSize( );

        SelectionBorder.RenderTransform = selectionBorderOffset;

        InitializeCommands( );
        ApplyToolbarScale( );

        Tools = new ToolSession(Ink, new DrawingAttributes
        {
            Color = Color.FromRgb(0xFF, 0x43, 0x45),
            Width = 3,
            Height = 3,
            StylusTip = StylusTip.Ellipse,
            FitToCurve = true
        });
        Tools.Changed += (_, _) => RenderTools( );
        Tools.FitToCurve = SettingsStore.Current.EffectiveFitToCurve;
        RenderTools( );

        Loaded += (_, _) => PlaceBar( );

        // 进入批注时先让点击落到下层窗口，拨开关或换工具再接管
        ApplyCursorMode(true);
    }

    /// <summary>
    /// 请求上一页
    /// </summary>
    public event EventHandler? PrevRequested;

    /// <summary>
    /// 请求下一页
    /// </summary>
    public event EventHandler? NextRequested;

    /// <summary>
    /// 请求结束批注
    /// </summary>
    public event EventHandler? ExitRequested;

    /// <summary>
    /// 把窗口钉到放映窗口的矩形上
    /// </summary>
    public void Follow( )
    {
        var handle = NativeMethods.FindSlideShowWindow( );
        if (NativeMethods.TryGetWindowBounds(handle, out var bounds))
        {
            NativeMethods.PinTopmost(new WindowInteropHelper(this).Handle, bounds);
        }
    }

    /// <summary>
    /// 铺满参考窗口所在的显示器
    /// </summary>
    /// <param name="reference">取显示器的窗口句柄</param>
    public void Fill(IntPtr reference)
    {
        if (NativeMethods.TryGetMonitorBounds(reference, out var bounds))
        {
            NativeMethods.PinTopmost(new WindowInteropHelper(this).Handle, bounds);
        }
    }

    /// <summary>
    /// 切到指定幻灯片；先回收上一页墨迹再绑定新集合。墨迹坐标与窗口左上角对齐
    /// </summary>
    /// <param name="ink">该页的墨迹集合，由调用方持有</param>
    /// <param name="index">页码，1 基</param>
    /// <param name="count">幻灯片总数</param>
    public void ShowSlide(StrokeCollection ink, int index, int count)
    {
        Normalize( );
        Ink.Strokes = ink;
        PageText.Text = $"{index} / {count}";
    }

    /// <summary>
    /// 把墨迹换算回窗口坐标并复位视图；保存批注前必须调用
    /// </summary>
    public void Normalize( )
    {
        var view = Ink.CurrentView;
        if (view != new View(1, 0, 0))
        {
            // 内容坐标 = (窗口坐标 + 偏移) / 缩放，逆向换回窗口坐标
            Ink.Strokes.Transform(new Matrix(view.Scale, 0, 0, view.Scale, -view.OffsetX, -view.OffsetY), false);
        }

        // 三次写入都不做预取，视图复位到 1:1 且不触发画布扩展
        Ink.CurrentScale = 1;
        Ink.OffsetX = 0;
        Ink.OffsetY = 0;

        SyncCanvasSize( );
    }

    // 输入模式的唯一写点：穿透时窗口只剩批注栏与翻页栏，批注时接管整窗
    private void ApplyCursorMode(bool cursor)
    {
        cursorMode = cursor;
        PassThroughToggle.IsChecked = cursor;
        UpdateSelectionBorderVisibility( );

        // 构造期还没有句柄，布局完成后由 LayoutUpdated 补写
        if (!IsLoaded)
        {
            return;
        }

        if (cursor)
        {
            UpdateWindowRegion( );
        }
        else
        {
            NativeMethods.ClearWindowRegion(new WindowInteropHelper(this).Handle);
        }
    }

    private void SyncCanvasSize( )
    {
        if (Ink.ActualWidth > 0 && Ink.ActualHeight > 0)
        {
            Ink.CanvasSize = new Size(Ink.ActualWidth, Ink.ActualHeight);
        }
    }

    private void ExitClick(object o, RoutedEventArgs e)
    {
        ExitRequested?.Invoke(this, EventArgs.Empty);
    }

    private void NextClick(object o, RoutedEventArgs e)
    {
        NextRequested?.Invoke(this, EventArgs.Empty);
    }

    private void PassThroughClick(object o, RoutedEventArgs e)
    {
        ApplyCursorMode(PassThroughToggle.IsChecked == true);
        Ink.ResetTouchState( );
    }

    private void PrevClick(object o, RoutedEventArgs e)
    {
        PrevRequested?.Invoke(this, EventArgs.Empty);
    }

    // 关闭前把当前页墨迹换算回窗口坐标，协调器在 Closed 里写盘
    private void WindowClosing(object o, CancelEventArgs e)
    {
        Normalize( );
    }

    private void WindowPreviewKeyDown(object o, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            ExitRequested?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
            return;
        }

        if (!pager)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.PageDown or Key.Space or Key.Right or Key.Down or Key.Enter:
                NextRequested?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
                break;
            case Key.PageUp or Key.Back or Key.Left or Key.Up:
                PrevRequested?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
                break;
        }
    }

    private void WindowSizeChanged(object o, SizeChangedEventArgs e)
    {
        PlaceBar( );
        ClampBar( );
        UpdateWindowRegion( );
    }

    private void WindowSourceInitialized(object o, EventArgs e)
    {
        NativeMethods.SetLayered(new WindowInteropHelper(this).Handle, true);

        // 批注栏随窗口尺寸与布局换位置，穿透时的形状要跟着刷新
        LayoutUpdated += (_, _) => UpdateWindowRegion( );
    }
}
