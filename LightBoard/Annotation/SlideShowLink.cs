using System;
using System.Runtime.InteropServices;

using LightBoard.External;

using NetOffice;
using NetOffice.PowerPointApi;

namespace LightBoard;

/// <summary>
/// 放映开始时的现场信息
/// </summary>
/// <param name="Slide">当前页，1 基</param>
/// <param name="Count">演示文稿的幻灯片总数</param>
/// <param name="FilePath">演示文稿的完整路径</param>
internal sealed record SlideShowStart(int Slide, int Count, string FilePath);

/// <summary>
/// 与运行中的 PowerPoint 的连接：订阅放映事件、翻页与结束放映。
/// 事件在 PowerPoint 的 COM 线程到达，订阅方自行切到 UI 线程
/// </summary>
internal sealed partial class SlideShowLink : IDisposable
{
    private Application? application;
    private SlideShowWindow? showWindow;
    private bool reportedMiss;
    private bool reportedEmpty;
    private bool reportedNoObject;
    private bool reportedSubscription;

    // NetOffice 的 Application 代理 Dispose 时会调 Quit，会关掉用户正在用的 PowerPoint
    static SlideShowLink( )
    {
        Core.Default.Settings.EnableAutomaticQuit = false;
    }

    /// <summary>
    /// 进入放映，参数为现场信息
    /// </summary>
    public event EventHandler<SlideShowStart>? Started;

    /// <summary>
    /// 翻页，参数为新的页码（1 基）
    /// </summary>
    public event EventHandler<int>? SlideChanged;

    /// <summary>
    /// 放映结束或连接断开
    /// </summary>
    public event EventHandler? Ended;

    /// <summary>
    /// 是否正在放映
    /// </summary>
    public bool InShow => showWindow is not null;

    /// <summary>
    /// 连接运行中的 PowerPoint 并订阅放映事件；已连接时返回 true，没有实例时返回 false
    /// </summary>
    public bool Connect( )
    {
        if (application is not null)
        {
            return true;
        }

        var lookup = PowerPointInstance.Find( );
        if (lookup.Application is null)
        {
            ReportMiss(lookup);
            return false;
        }

        reportedMiss = false;

        var running = new Application(null, lookup.Application);

        try
        {
            running.SlideShowBeginEvent += SlideShowBegan;
            running.SlideShowNextSlideEvent += SlideShowAdvanced;
            running.SlideShowEndEvent += SlideShowEnded;
            application = running;
            reportedSubscription = false;
        }
        catch (COMException e)
        {
            if (!reportedSubscription)
            {
                reportedSubscription = true;
                Note($"订阅放映事件失败：{e.Message}（0x{e.HResult:X8}）");
            }

            running.Dispose( );
            return false;
        }

        Note("已连接 PowerPoint");
        return true;
    }

    /// <summary>
    /// 按放映窗口判定是否已进入放映；开始事件没送到或连上时已在放映都能靠它接上
    /// </summary>
    public bool TryEnterShow( )
    {
        if (application is null || showWindow is not null)
        {
            return false;
        }

        if (NativeMethods.FindSlideShowWindow( ) == IntPtr.Zero)
        {
            if (!reportedEmpty)
            {
                reportedEmpty = true;
                Note("没有放映窗口");
            }

            return false;
        }

        reportedEmpty = false;

        showWindow = ShowWindowFromCollection( );
        if (showWindow is null)
        {
            if (!reportedNoObject)
            {
                reportedNoObject = true;
                Note("有放映窗口，但 COM 取不到放映对象");
            }

            return false;
        }

        reportedNoObject = false;

        if (TryReadShow( ) is not { } start)
        {
            showWindow = null;
            return false;
        }

        Started?.Invoke(this, start);
        return true;
    }

    private SlideShowWindow? ShowWindowFromCollection( )
    {
        try
        {
            return application!.SlideShowWindows.Count == 0 ? null : application.SlideShowWindows[1];
        }
        catch (COMException e)
        {
            Report(e, "读取放映窗口集合失败");
            return null;
        }
    }

    public void Dispose( )
    {
        var running = application;
        var window = showWindow;
        application = null;
        showWindow = null;

        window?.Dispose( );

        if (running is null)
        {
            return;
        }

        try
        {
            running.SlideShowBeginEvent -= SlideShowBegan;
            running.SlideShowNextSlideEvent -= SlideShowAdvanced;
            running.SlideShowEndEvent -= SlideShowEnded;

            // 静态构造已关闭自动退出，这里的 Dispose 只释放代理
            running.Dispose( );
        }
        catch (COMException e)
        {
            Note($"释放 PowerPoint 失败：{e.Message}（0x{e.HResult:X8}）");
        }
    }

    /// <summary>
    /// 连接是否仍有效；PowerPoint 退出后 COM 代理会失效
    /// </summary>
    public bool StillAlive( )
    {
        if (application is null)
        {
            return false;
        }

        try
        {
            _ = application.SlideShowWindows.Count;
            return true;
        }
        catch (COMException e) when (IsBusy(e))
        {
            return true;
        }
        catch (COMException e)
        {
            Note($"连接已失效：{e.Message}（0x{e.HResult:X8}）");
            return false;
        }
    }

    public void Next( )
    {
        Run(static view => view.Next( ));
    }

    public void Previous( )
    {
        Run(static view => view.Previous( ));
    }

    public void ExitShow( )
    {
        Run(static view => view.Exit( ));
    }

    /// <summary>
    /// 切换 PowerPoint 放映视图中的「查看所有幻灯片」屏幕
    /// </summary>
    public void ToggleSlideNavigation( )
    {
        var window = showWindow;
        if (window is null)
        {
            return;
        }

        try
        {
            // 开合的真相源在 PowerPoint 侧，读状态再反转，不自行记账
            var navigation = window.SlideNavigation;
            navigation.Visible = !navigation.Visible;
        }
        catch (COMException e)
        {
            Report(e, "切换查看所有幻灯片失败");
        }
    }

    // COM 调用必须在创建代理的线程上：这里都在 UI 线程，PowerPoint 忙碌时只阻塞这一帧
    private void Run(Action<SlideShowView> action)
    {
        var window = showWindow;
        if (window is null)
        {
            return;
        }

        try
        {
            action(window.View);
        }
        catch (COMException e)
        {
            Note($"执行放映命令失败：{e.Message}（0x{e.HResult:X8}）");
            showWindow = null;
            Ended?.Invoke(this, EventArgs.Empty);
        }
    }

    // 已有放映时不接管后来的：批注栏只有一个，翻页也只跟接管的那场
    private void SlideShowBegan(SlideShowWindow wn)
    {
        if (showWindow is not null)
        {
            Note("已在放映，忽略新的放映");
            return;
        }

        showWindow = wn;

        if (TryReadShow( ) is { } start)
        {
            Started?.Invoke(this, start);
            return;
        }

        // 读不到放映信息时交回轮询重试，否则这一场再也接不上
        showWindow = null;
    }

    private void SlideShowAdvanced(SlideShowWindow _)
    {
        var window = showWindow;
        if (window is null)
        {
            return;
        }

        try
        {
            SlideChanged?.Invoke(this, window.View.CurrentShowPosition);
        }
        catch (COMException e)
        {
            Note($"读取放映页码失败：{e.Message}（0x{e.HResult:X8}）");
            showWindow = null;
            Ended?.Invoke(this, EventArgs.Empty);
        }
    }

    private void SlideShowEnded(Presentation presentation)
    {
        if (showWindow is null)
        {
            return;
        }

        // 并发的另一场结束时不动接管的那场
        try
        {
            if (!string.Equals(presentation.FullName, showWindow.Presentation.FullName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }
        catch (COMException e)
        {
            Note($"判断放映归属失败：{e.Message}（0x{e.HResult:X8}）");
        }

        showWindow = null;
        Ended?.Invoke(this, EventArgs.Empty);
    }

    private SlideShowStart? TryReadShow( )
    {
        var window = showWindow;
        if (window is null || application is null)
        {
            return null;
        }

        try
        {
            var presentation = window.Presentation;
            return new SlideShowStart(
                window.View.CurrentShowPosition,
                presentation.Slides.Count,
                presentation.FullName);
        }
        catch (COMException e)
        {
            Report(e, "读取放映信息失败");
            return null;
        }
    }
}
