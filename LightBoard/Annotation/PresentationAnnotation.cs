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
    private static AnnotationBar? bar;

    /// <summary>
    /// 开始或停止监听放映；停止时结束当前会话并保存批注
    /// </summary>
    public static void SetEnabled(bool enabled)
    {
        if (!enabled)
        {
            poll?.Stop( );
            poll = null;

            CloseBar( );
            link?.Dispose( );
            link = null;
            return;
        }

        if (poll is not null)
        {
            return;
        }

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

    private static void Poll( )
    {
        if (link is null)
        {
            var created = new SlideShowLink( );
            created.Started += (_, start) => Begin(start);
            created.SlideChanged += (_, slide) => SwitchTo(slide);
            created.Ended += (_, _) => CloseBar( );
            link = created;
        }

        if (!link.Connect( ))
        {
            return;
        }

        // 开始事件没送到时靠放映窗口数量兜住，迟一个轮询周期进入
        if (bar is null)
        {
            _ = link.TryEnterShow( );
        }

        // 放映期间只查本地句柄：PowerPoint 崩溃时结束事件不会到达
        if (link.InShow)
        {
            if (bar is not null && NativeMethods.FindSlideShowWindow( ) == IntPtr.Zero)
            {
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
        CloseBar( );

        App.LogMessage($"放映批注：进入放映，{start.Count} 页");

        var current = new SlideSession(start);
        current.MoveTo(start.Slide - 1);
        session = current;

        var window = new AnnotationBar(AnnotationBarMode.SlideShow);
        window.PrevRequested += (_, _) => link?.Previous( );
        window.NextRequested += (_, _) => link?.Next( );
        window.ExitRequested += (_, _) => link?.ExitShow( );
        window.Closed += (_, _) => EndSession( );
        bar = window;

        window.Show( );
        window.Follow( );
        window.ShowSlide(current.Current, current.Index + 1, current.Count);
    }

    private static void SwitchTo(int slide)
    {
        if (session is null || bar is null)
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

        // 窗口化放映或换屏后矩形会变，翻页时顺带重新定位
        bar.Follow( );
    }

    private static void CloseBar( )
    {
        var window = bar;
        if (window is null)
        {
            return;
        }

        bar = null;
        window.Close( );
    }

    // 批注栏关闭是会话的唯一出口：窗口先在自己的 Closing 里换算墨迹坐标
    private static void EndSession( )
    {
        bar = null;

        var current = session;
        session = null;

        if (current is null)
        {
            return;
        }

        try
        {
            if (current.HasInk)
            {
                PresentationStore.Save(current.FilePath, current.Slides);
            }
            else
            {
                PresentationStore.Delete(current.FilePath);
            }
        }
        catch (Exception e)
        {
            App.LogException(e);
        }
    }
}
