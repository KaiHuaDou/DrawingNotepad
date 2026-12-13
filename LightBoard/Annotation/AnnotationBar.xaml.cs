using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;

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
public sealed partial class AnnotationBar : Window
{
    private static readonly TimeSpan FollowInterval = TimeSpan.FromMilliseconds(500);
    private readonly InkCanvasNext.InkCanvasNext Ink;
    private DispatcherTimer? follow;
    private bool cursorMode;

    /// <summary>
    /// 当前打开的批注栏；同一时刻最多一个
    /// </summary>
    public static AnnotationBar? Current { get; private set; }

    /// <summary>
    /// 批注栏的用途
    /// </summary>
    public AnnotationBarMode Mode { get; }

    /// <summary>
    /// 画布上的墨迹；屏幕批注进出时用它带走上一次的批注
    /// </summary>
    public StrokeCollection Strokes
    {
        get => Ink.Strokes;
        set
        {
            Ink.Strokes = value;
            UpdateInkOverlay( );
        }
    }

    // 只经 Open 创建：批注栏同一时刻只能有一个
    private AnnotationBar(AnnotationBarMode mode)
    {
        InitializeComponent( );

        Mode = mode;
        Title = mode == AnnotationBarMode.SlideShow ? "放映批注" : "屏幕批注";

        var pagerVisibility = mode == AnnotationBarMode.SlideShow ? Visibility.Visible : Visibility.Collapsed;
        LeftPager.Visibility = pagerVisibility;
        RightPager.Visibility = pagerVisibility;

        // 屏幕批注只剩这一个窗口，进入即接管键盘；放映批注不抢 PowerPoint 的焦点
        ShowActivated = mode != AnnotationBarMode.SlideShow;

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
            // 粗细滑动条的档位自 2 起、步长 2，默认笔宽取档位上的 4
            Width = 4,
            Height = 4,
            StylusTip = StylusTip.Ellipse,
            FitToCurve = true
        });
        Tools.Changed += (_, _) => RenderTools( );
        Tools.FitToCurve = SettingsStore.Current.EffectiveFitToCurve;
        ShapeBar.Tools = Tools;
        SelectionColorBar.Tools = Tools;
        RenderTools( );

        Loaded += (_, _) =>
        {
            PlaceBar( );
            UpdateInkOverlay( );
        };

        // 进入批注时先让点击落到下层窗口，拨开关或换工具再接管
        ApplyCursorMode(true);
    }

    /// <summary>
    /// 打开批注栏；已有批注栏时先关掉它。旧栏的 Closed 负责还原主窗口与保存批注
    /// </summary>
    public static AnnotationBar Open(AnnotationBarMode mode)
    {
        Current?.Close( );

        var bar = new AnnotationBar(mode);
        bar.Closed += (_, _) =>
        {
            if (ReferenceEquals(Current, bar))
            {
                Current = null;
            }
        };

        bar.Show( );
        Current = bar;
        return bar;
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
    /// 点页码时触发；跳页方式由宿主决定
    /// </summary>
    public event EventHandler? PageRequested;

    /// <summary>
    /// 请求结束批注
    /// </summary>
    public event EventHandler? ExitRequested;

    /// <summary>
    /// 把窗口钉到放映窗口的矩形上，并在放映期间持续重钉。
    /// 放映窗口会重新抢回最前，钉一次会被整窗盖住
    /// </summary>
    public void Follow( )
    {
        follow ??= new DispatcherTimer(FollowInterval, DispatcherPriority.Normal, (_, _) => Pin( ), Dispatcher);
        follow.Start( );
        Pin( );
    }

    private void Pin( )
    {
        var show = NativeMethods.FindSlideShowWindow( );
        if (NativeMethods.TryGetWindowBounds(show, out var bounds))
        {
            NativeMethods.PinTopmost(new WindowInteropHelper(this).Handle, bounds);
            FollowInkOverlay( );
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
    /// 切到指定幻灯片；先回收上一页墨迹再绑定新集合。墨迹坐标以窗口左上角为原点
    /// </summary>
    /// <param name="ink">该页的墨迹集合，由调用方持有</param>
    /// <param name="index">页码，1 基</param>
    /// <param name="count">幻灯片总数</param>
    public void ShowSlide(StrokeCollection ink, int index, int count)
    {
        Normalize( );
        Ink.Strokes = ink;
        UpdateInkOverlay( );

        var label = $"{index} / {count}";
        LeftPageButton.Content = label;
        RightPageButton.Content = label;
    }

    // 把墨迹换算回窗口坐标并复位视图；保存批注前必须调用。
    // 缩放由画布的 LayoutTransform 承担，笔宽也随视图放大，换算几何时一并换算笔宽
    private void Normalize( )
    {
        var view = Ink.CurrentView;
        if (view != new View(1, 0, 0))
        {
            Ink.Strokes.Transform(new Matrix(view.Scale, 0, 0, view.Scale, -view.OffsetX, -view.OffsetY), true);
        }

        // 三个 setter 都关掉预取，复位后不扩展画布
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
        ShapeBar.Active = !cursor;
        SelectionColorBar.Active = !cursor;
        UpdateSelectionBorderVisibility( );
        RenderTools( );

        // 构造期还没有句柄，布局完成后由 LayoutUpdated 补写
        if (!IsLoaded)
        {
            return;
        }

        if (cursor)
        {
            UpdateWindowRegion( );
            UpdateInkOverlay( );
        }
        else
        {
            // 先收掉覆盖层，再放整窗，避免两处墨迹同时出现
            UpdateInkOverlay( );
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

    private void PageClick(object o, RoutedEventArgs e)
    {
        PageRequested?.Invoke(this, EventArgs.Empty);
    }

    private void PassThroughClick(object o, RoutedEventArgs e)
    {
        ApplyCursorMode(PassThroughToggle.IsChecked == true);
        Ink.ResetTouchState( );
    }

    // 穿透时点工具条上任意控件都回到批注；穿透开关自己除外。
    // 挂在点击之后：控件先算出自己的新状态，再按它重画勾选
    private void ToolRowClick(object o, RoutedEventArgs e)
    {
        if (cursorMode && !ReferenceEquals(e.Source, PassThroughToggle))
        {
            ApplyCursorMode(false);
        }
    }

    private void PrevClick(object o, RoutedEventArgs e)
    {
        PrevRequested?.Invoke(this, EventArgs.Empty);
    }

    // 关闭前把当前页墨迹换算回窗口坐标，协调器在 Closed 里写盘
    private void WindowClosing(object o, CancelEventArgs e)
    {
        follow?.Stop( );
        CloseInkOverlay( );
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

        if (Mode != AnnotationBarMode.SlideShow)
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
