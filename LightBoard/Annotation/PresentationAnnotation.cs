using System;
using System.Windows.Threading;

using LightBoard.External;

namespace LightBoard;

/// <summary>
/// 放映批注的协调：连接 PowerPoint、随放映页切换批注页、退出时写盘。
/// 与板状态无关，批注只存在自己的会话里
/// </summary>
internal static class PresentationAnnotation
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    private static DispatcherTimer? poll;
    private static SlideShowLink? link;
    private static SlideSession? session;

    // 批注栏只有一个，屏幕批注在场时不归这里管
    private static bool InBar => AnnotationBar.Current is { Mode: AnnotationBarMode.SlideShow };

    /// <summary>
    /// 开始或停止监听放映；停止时结束当前会话并保存批注
    /// </summary>
    public static void SetEnabled(bool enabled)
    {
        if (!enabled)
        {
            if (poll is not null)
            {
                poll.Stop( );
                poll = null;
                App.LogMessage("放映批注：停止监听放映");
            }

            CloseBar( );
            link?.Dispose( );
            link = null;
            return;
        }

        if (poll is not null)
        {
            return;
        }

        App.LogMessage("放映批注：开始监听放映");
        poll = new DispatcherTimer(PollInterval, DispatcherPriority.Normal, (_, _) => Tick( ), Dispatcher.CurrentDispatcher);
        poll.Start( );
        Tick( );
    }

    private static void Tick( )
    {
        try
        {
            Poll( );
        }
        catch (Exception e)
        {
            // 轮询在计时器回调里，一次失败不应当把整个程序带下去
            App.LogException(e);
        }
    }

    // 放映事件来自 PowerPoint 的 COM 线程，窗口与墨迹只能在 UI 线程碰
    private static void Post(Dispatcher ui, Action action)
    {
        if (ui.CheckAccess( ))
        {
            Guarded(action);
            return;
        }

        _ = ui.BeginInvoke(( ) => Guarded(action));
    }

    // 事件回调里的一次失败不应当把整个程序带下去
    private static void Guarded(Action action)
    {
        try
        {
            action( );
        }
        catch (Exception e)
        {
            App.LogException(e);
        }
    }

    private static void Poll( )
    {
        var ui = Dispatcher.CurrentDispatcher;

        if (link is null)
        {
            var created = new SlideShowLink( );
            created.Started += (_, start) => Post(ui, ( ) => Begin(start));
            created.SlideChanged += (_, slide) => Post(ui, ( ) => SwitchTo(slide));
            created.Ended += (_, _) => Post(ui, CloseBar);
            link = created;
        }

        if (!link.Connect( ))
        {
            return;
        }

        // 开始事件没送到时靠放映窗口数量兜住，迟一个轮询周期进入
        if (!InBar)
        {
            _ = link.TryEnterShow( );
        }

        // 放映期间只查本地句柄：PowerPoint 崩溃时结束事件不会到达
        if (link.InShow)
        {
            if (InBar && NativeMethods.FindSlideShowWindow( ) == IntPtr.Zero)
            {
                App.LogMessage("放映批注：放映窗口已消失，关闭批注栏");
                CloseBar( );
                link.Dispose( );
                link = null;
            }

            return;
        }

        if (link.StillAlive( ))
        {
            return;
        }

        link.Dispose( );
        link = null;
    }

    private static void Begin(SlideShowStart start)
    {
        // 先关旧栏再建会话：旧栏在 Closed 里写盘，新会话读盘要拿到刚写完的文件
        CloseBar( );

        App.LogMessage($"放映批注：进入放映：{start.FilePath}（共 {start.Count} 页）");

        var current = new SlideSession(start);
        current.MoveTo(start.Slide - 1);
        session = current;

        // 开新栏会先关掉屏幕批注，它的 Closed 负责还原主窗口
        var window = AnnotationBar.Open(AnnotationBarMode.SlideShow);
        window.PrevRequested += (_, _) => link?.Previous( );
        window.NextRequested += (_, _) => link?.Next( );
        window.PageRequested += (_, _) => link?.ShowSlideNavigation( );
        window.ExitRequested += (_, _) => link?.ExitShow( );
        window.Closed += (_, _) => EndSession(current);

        window.Follow( );
        window.ShowSlide(current.Current, current.Index + 1, current.Count);
    }

    private static void SwitchTo(int slide)
    {
        if (session is null || AnnotationBar.Current is not { Mode: AnnotationBarMode.SlideShow } bar)
        {
            return;
        }

        var index = slide - 1;
        if (index == session.Index)
        {
            return;
        }

        session.MoveTo(index);
        bar.ShowSlide(session.Current, session.Index + 1, session.Count);
        App.LogMessage($"放映批注：翻到第 {session.Index + 1} / {session.Count} 页");

        // 窗口化放映或换屏后矩形会变，翻页时顺带重新定位
        bar.Follow( );
    }

    // 只关放映批注栏；屏幕批注不归这里管
    private static void CloseBar( )
    {
        if (AnnotationBar.Current is { Mode: AnnotationBarMode.SlideShow } bar)
        {
            bar.Close( );
        }
    }

    // 批注栏关闭是会话的唯一出口：窗口先在自己的 Closing 里换算墨迹坐标。
    // 关掉的不是当前会话时只写盘，不清 session
    private static void EndSession(SlideSession current)
    {
        if (ReferenceEquals(session, current))
        {
            session = null;
        }

        try
        {
            if (current.HasInk)
            {
                PresentationStore.Save(current.FilePath, current.Slides);
                App.LogMessage($"放映批注：结束放映，已保存批注：{current.FilePath}");
            }
            else
            {
                PresentationStore.Delete(current.FilePath);
                App.LogMessage($"放映批注：结束放映，没有批注：{current.FilePath}");
            }
        }
        catch (Exception e)
        {
            App.LogException(e);
        }
    }
}
