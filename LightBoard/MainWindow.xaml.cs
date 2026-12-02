using System;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

using InkCanvasNext;

using LightBoard.External;

namespace LightBoard;

public partial class MainWindow : Window
{    internal readonly InkCanvasNext.InkCanvasNext CanvasNext;

    private readonly DispatcherTimer timeTimer;
    private readonly DispatcherTimer iconTimer;

    private TimerWindow? timerWindow;
    private LotteryWindow? lotteryWindow;
    private SettingsWindow? settingsWindow;
    private string? switchOutIconPath;

    public MainWindow( )
    {
        InitializeComponent( );

#if !OPENCV
        // 不含 OpenCV 的构建没有视频展台，菜单项保留并说明原因
        VideoMenuItem.IsCheckable = false;
        VideoMenuItem.Click += VideoMenuItemClick;
#else
        WireCameraOverlay( );
#endif

        // 图标提取要枚举进程并调 Shell，放到窗口显示后再取
        Loaded += (_, _) => Dispatcher.InvokeAsync(RefreshSwitchOutIcon, DispatcherPriority.Background);

        if (Resources["MajorGridBrush"] is DrawingBrush gridBrush)
        {
            gridBrush.Freeze( );
        }

        ApplyToolbarScale( );

        AutoRevert = SettingsStore.Current.EffectiveToolAutoRevert;
        AutoRevertCount = SettingsStore.Current.EffectiveToolAutoRevertCount;
        ShowRevertCount = SettingsStore.Current.EffectiveShowRevertCount;

        CanvasNext = new InkCanvasNext.InkCanvasNext(CanvasViewport.CanvasSize, CanvasViewport.InitialOffset, SettingsStore.Current.CreateCanvasOptions( ))
        {
            Background = MajorGridBrush
        };
        SelectionBorder.RenderTransform = selectionBorderOffset;
        CanvasNext.SelectionChanged += CanvasNextSelectionChanged;
        CanvasNext.StrokesChanged += CanvasNextStrokesChanged;
        CanvasNext.ContentShifted += CanvasNextContentShifted;
        CanvasNext.OperationCompleted += CanvasOperationCompleted;
        CanvasNext.DrawingAttributesChanged += CanvasNextDrawingAttributesChanged;
        MainGrid.Children.Insert(0, CanvasNext);
        InitializeCommands( );

        CanvasNext.EdgeHintsChanged += (_, _) => UpdateEdgeHintButtons( );
        CenterBorder.SizeChanged += (_, _) =>
        {
            UpdateEdgeHintMargin( );
#if OPENCV
            UpdateCameraBarMargin( );
#endif
        };
        UpdateEdgeHintMargin( );

        colorRadio ??= DefaultColorRadio;
        thicknessRadio ??= DefaultThicknessRadio;
        pen = CanvasNext.DrawingAttributes.DrawingAttributes;
        FitToCurve = SettingsStore.Current.EffectiveFitToCurve;
        BoardState.InitializePages( );
        BoardState.PageChanged += OnPageChanged;

        if (App.PendingOpen is { } pendingOpen)
        {
            // 构造期打开会把读盘与背景注册压在首帧之前
            Loaded += (_, _) => Dispatcher.InvokeAsync(( ) => RequestOpenFile(pendingOpen), DispatcherPriority.Background);
        }

        OnPageChanged(this, EventArgs.Empty);

        ApplyAppearance( );

        RefreshToolChecks( );
        TrackToolIdentity( );
        UpdateRevertLabel( );

        CanvasNext.ViewOrSelectionChanged += (_, _) => UpdateSelectionBorderPosition( );
        DebugLayer.Children.Add(new DebugVisual(CanvasNext));
        HelpLayer.Children.Add(CreateHelpVisual( ));

        timeTimer = new(
            TimeSpan.FromSeconds(1),
            DispatcherPriority.Normal,
            (o, e) => TimeText.Text = $"{DateTime.Now:HH:mm}",
            Dispatcher.CurrentDispatcher
        );
        timeTimer.Start( );

        // 目标进程可能在首次提取之后才启动或退出，低优先级轮询不抢占输入
        iconTimer = new(
            TimeSpan.FromMinutes(1),
            DispatcherPriority.Background,
            (o, e) => RefreshSwitchOutIcon( ),
            Dispatcher.CurrentDispatcher
        );
        iconTimer.Start( );
    }
#if !OPENCV
    private void VideoMenuItemClick(object o, RoutedEventArgs e)
    {
        App.ShowInfo("当前版本不含视频展台", "视频展台依赖 OpenCV，可改用文件名带 -cv 后缀的版本。");
    }
#endif

    /// <summary>
    /// 底侧提示按钮让开主工具栏：收起与展开的高度都取 Border 本地高度乘倍率，另加外边距与 9 DIP 间隙
    /// </summary>
    private double EdgeHintBottomMargin( )
    {
        return EdgeHintGap(CenterBorder.ActualHeight, CenterBorder.Margin.Bottom, toolbarScale);
    }

    private void CanvasNextSelectionChanged(object? o, EventArgs e)
    {
        TrackSelectionSession( );
        SyncSelectionStyle( );

        if (CanvasNext.DrawingAttributes.Mode != InkCanvasNextMode.Select || CanvasNext.SelectedCount == 0)
        {
            SelectionBorder.Visibility = Visibility.Collapsed;
            return;
        }

        SelectionBorder.Visibility = Visibility.Visible;
        UpdateSelectionBorderPosition( );
    }

    private void CanvasNextContentShifted(object? o, InkCanvasContentShiftedEventArgs e)
    {
        // 换页过渡中可能先平移上一页的墨迹：按集合归属找到真正被平移的页
        var page = ReferenceEquals(BoardState.CurrentPage.Strokes, e.Strokes)
            ? BoardState.CurrentPage
            : BoardState.Pages.FirstOrDefault(p => ReferenceEquals(p.Strokes, e.Strokes));

        if (page is null)
        {
            return;
        }

        page.RebaseContent(e.Offset, page.Scale);

#if OPENCV
        if (ReferenceEquals(videoPage, page)
            && ReferenceEquals(page, BoardState.CurrentPage)
            && !videoArea.IsEmpty)
        {
            videoArea = new Rect(
                videoArea.X + e.Offset.X,
                videoArea.Y + e.Offset.Y,
                videoArea.Width,
                videoArea.Height);
        }
#endif
    }

    private void CanvasNextStrokesChanged(object? o, InkCanvasStrokesChangedEventArgs e)
    {
        Dirty = true;
        BoardState.MarkChanged( );
        BoardState.CurrentPage.InvalidatePreview( );

        if (CanvasNext.DrawingAttributes.Mode != InkCanvasNextMode.Select || CanvasNext.SelectedCount == 0)
        {
            SelectionBorder.Visibility = Visibility.Collapsed;
            return;
        }

        UpdateSelectionBorderPosition( );
    }

    private void CloseWindowClick(object o, RoutedEventArgs e)
    {
        Close( );
    }

    private void MinimizeWindowClick(object o, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    // 也由 InvokeAsync 延迟调用：那里的异常只进返回的 DispatcherOperation，没人观察就丢失
    private void RefreshSwitchOutIcon( )
    {
        try
        {
            var path = ProgramIcon.ProcessPath(SettingsStore.Current.EffectiveSwitchOutProcess);

            // 每分钟只核对主模块路径，路径未变不重复走 Shell 提取
            if (path == switchOutIconPath)
            {
                return;
            }

            var icon = path is null ? null : ProgramIcon.FromFile(path, 48);

            // 提取失败不记路径，下一分钟重试
            if (path is not null && icon is null)
            {
                return;
            }

            switchOutIconPath = path;
            SwitchOutButton.Content = icon;
        }
        catch (Exception e)
        {
            App.LogException(e);
        }
    }

    private void SwitchOutClick(object o, RoutedEventArgs e)
    {
        NativeMethods.SwitchTo(SettingsStore.Current.EffectiveSwitchOutProcess);
        RefreshSwitchOutIcon( );
    }

    private void UpdateWindowRegion( )
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        var hWnd = new WindowInteropHelper(this).Handle;

        if (hWnd == IntPtr.Zero || PassThroughBorder == null)
        {
            return;
        }

        if (PassThroughBorder.ActualHeight <= 0
          || PassThroughBorder.ActualWidth <= 0
          || PassThroughBorder.Visibility != Visibility.Visible)
        {
            NativeMethods.ClearWindowRegion(hWnd);
            return;
        }

        var transform = PassThroughBorder.TransformToAncestor(this);
        var borderRect = transform.TransformBounds(new Rect(PassThroughBorder.RenderSize));
        borderRect.Inflate(-2, -2);

        NativeMethods.SetWindowRegion(hWnd, ActualWidth, ActualHeight, dpi, borderRect);
    }

    private void WindowDeactivated(object o, EventArgs e)
    {
        CanvasNext.ResetTouchState( );
    }

    private void WindowSourceInitialized(object o, EventArgs e)
    {
        PassThroughBorder.LayoutUpdated += (_, _) => UpdateWindowRegion( );
        LocationChanged += (_, _) => UpdateWindowRegion( );
        SizeChanged += (_, _) => UpdateWindowRegion( );
        Loaded += (_, _) => UpdateWindowRegion( );

        if (PresentationSource.FromVisual(this) is HwndSource source)
        {
            source.AddHook(WindowMessageHook);
        }
    }

    // 窗口没有菜单栏：Alt 单独松开时丢弃系统菜单激活，否则窗口进入菜单模式，鼠标滚轮被菜单循环取走，
    // 要点击窗口才恢复。Alt+字母 的 lParam 非零，助记键行为不受影响
    private static IntPtr WindowMessageHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WM_MOVING = 0x0216;
        const int WM_SYS_COMMAND = 0x0112;
        const int SC_KEYMENU = 0xF100;
        const int SC_MOVE = 0xF010;

        switch (message)
        {
            case WM_SYS_COMMAND:
                var sc = wParam.ToInt64( ) & 0xFFF0;
                if (sc == SC_KEYMENU && lParam == nint.Zero)
                {
                    handled = true;
                }
                else if (sc == SC_MOVE)
                {
                    handled = true;
                }

                break;
            case WM_MOVING:
                handled = true;
                return new nint(1);
        }

        return IntPtr.Zero;
    }
}
