using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

using LightBoard.External;

using NetOffice;
using NetOffice.PowerPointApi;

namespace LightBoard;

/// <summary>
/// 放映开始时的现场信息
/// </summary>
internal sealed class SlideShowStart(int slide, int count, string filePath)
{
    /// <summary>
    /// 当前页，1 基
    /// </summary>
    public int Slide { get; } = slide;

    /// <summary>
    /// 演示文稿的幻灯片总数
    /// </summary>
    public int Count { get; } = count;

    /// <summary>
    /// 演示文稿的完整路径
    /// </summary>
    public string FilePath { get; } = filePath;
}

/// <summary>
/// 与运行中的 PowerPoint 的连接：订阅放映事件、翻页与结束放映
/// </summary>
internal sealed class SlideShowLink : IDisposable
{
    private const int CallRejected = unchecked((int) 0x80010001);
    private const int RetryLater = unchecked((int) 0x8001010A);

    private Application? application;
    private SlideShowWindow? showWindow;
    private bool reportedMiss;
    private bool reportedEmpty;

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
    /// 是否已连上 PowerPoint；连接失败时下次仍可重试
    /// </summary>
    public bool Connected => application is not null;

    /// <summary>
    /// 是否正在放映
    /// </summary>
    public bool InShow => showWindow is not null;

    /// <summary>
    /// 连接运行中的 PowerPoint 并订阅放映事件；已连接或没有实例时返回 false
    /// </summary>
    public bool Connect( )
    {
        if (application is not null)
        {
            return true;
        }

        var comObject = FindApplication( );
        if (comObject is null)
        {
            ReportMiss( );
            return false;
        }

        reportedMiss = false;

        var running = new Application(null, comObject);

        try
        {
            running.SlideShowBeginEvent += SlideShowBegan;
            running.SlideShowNextSlideEvent += SlideShowAdvanced;
            running.SlideShowEndEvent += SlideShowEnded;
            application = running;
        }
        catch (COMException)
        {
            running.Dispose( );
            return false;
        }

        _ = TryEnterShow( );
        Note("已连接 PowerPoint");
        return true;
    }    /// <summary>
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
            Note("有放映窗口，但 COM 取不到放映对象");
            return false;
        }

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

    // NetOffice 的 GetActiveInstance 按 TypeDescriptor 的类名匹配，认不出运行对象表里的条目
    private static object? FindApplication( )
    {
        try
        {
            if (NativeMethods.GetRunningObject("PowerPoint.Application") is { } direct)
            {
                return direct;
            }
        }
        catch (COMException) { }

        // PowerPoint 通常只把打开的演示文稿登记进运行对象表，Application 要从文稿反查
        foreach (var document in NativeMethods.GetRunningObjects(IsPresentationFile))
        {
            object? owner = null;
            try
            {
                owner = document.GetType( ).InvokeMember(
                    "Application",
                    BindingFlags.GetProperty,
                    null,
                    document,
                    null,
                    CultureInfo.InvariantCulture);
            }
            catch (Exception e) when (e is COMException or TargetInvocationException or MissingMethodException)
            {
            }
            finally
            {
                _ = Marshal.ReleaseComObject(document);
            }

            if (owner is not null)
            {
                return owner;
            }
        }

        return null;
    }

    private static bool IsPresentationFile(string name)
    {
        var extension = Path.GetExtension(name);
        return extension.Equals(".pptx", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".pptm", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".ppt", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".ppsx", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".ppsm", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".pps", StringComparison.OrdinalIgnoreCase);
    }

    // 连接失败对外是静默的：PowerPoint 在跑却连不上时留一条记录，便于定位
    private void ReportMiss( )
    {
        if (reportedMiss)
        {
            return;
        }

        try
        {
            if (Process.GetProcessesByName("POWERPNT").Length == 0)
            {
                return;
            }
        }
        catch (InvalidOperationException)
        {
            return;
        }

        reportedMiss = true;
        Note("PowerPoint 正在运行，但运行对象表里没有可连接的条目");
    }

    private static void Note(string message)
    {
        App.LogMessage($"放映批注：{message}");
    }

    // 忙时的拒绝调用不算故障：PowerPoint 进放映或读盘期间会短暂拒绝跨进程调用
    private static bool IsBusy(COMException e)
    {
        return e.ErrorCode is CallRejected or RetryLater;
    }

    private static void Report(COMException e, string message)
    {
        if (!IsBusy(e))
        {
            Note($"{message}：{e.Message}");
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
        catch (COMException) { }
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
            Note($"连接已失效：{e.Message}");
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
        catch (COMException)
        {
            showWindow = null;
            Ended?.Invoke(this, EventArgs.Empty);
        }
    }

    private void SlideShowBegan(SlideShowWindow wn)
    {
        showWindow = wn;

        if (TryReadShow( ) is { } start)
        {
            Started?.Invoke(this, start);
        }
    }

    private void SlideShowAdvanced(SlideShowWindow wn)
    {
        showWindow = wn;

        try
        {
            SlideChanged?.Invoke(this, wn.View.CurrentShowPosition);
        }
        catch (COMException)
        {
            showWindow = null;
            Ended?.Invoke(this, EventArgs.Empty);
        }
    }

    private void SlideShowEnded(Presentation presentation)
    {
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
