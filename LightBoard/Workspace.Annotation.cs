using System;
using System.IO;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Interop;

namespace LightBoard;

// 屏幕批注与放映批注：共用唯一的批注栏，按可见条件切换
internal static partial class Workspace
{
    private static AnnotationBar? screenBar;
    private static AnnotationBar? presentationBar;
    private static StrokeCollection? screenInk;
    private static bool boardSuspended;

    public static bool ScreenEnabled
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            if (value && BoardShown && board is not null)
            {
                board.WindowState = WindowState.Minimized;
            }

            SyncVisibility( );
            NotifyChanged( );
        }
    }

    public static bool PresentationEnabled
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            PresentationAnnotation.SetEnabled(value);
            NotifyChanged( );
        }
    } = true;

    public static bool PresentationShowing { get; private set; }

    internal static AnnotationBar OpenPresentationBar( )
    {
        // 最小化的白板不挡放映，保持原样即可；只隐藏显示中的白板
        if (!boardSuspended && board is { IsVisible: true, WindowState: not WindowState.Minimized })
        {
            boardSuspended = true;
            board.Hide( );
        }

        PresentationShowing = true;
        SyncVisibility( );

        var bar = AnnotationBar.Open(AnnotationBarMode.SlideShow);
        presentationBar = bar;
        bar.Closed += (_, _) =>
        {
            if (!ReferenceEquals(presentationBar, bar))
            {
                return;
            }

            presentationBar = null;
            PresentationShowing = false;
            NotifyChanged( );
        };
        NotifyChanged( );
        return bar;
    }

    internal static void ClosePresentationBar( )
    {
        presentationBar?.Close( );
    }

    internal static void EndPresentation( )
    {
        ClosePresentationBar( );
        if (exiting)
        {
            return;
        }

        if (boardSuspended)
        {
            boardSuspended = false;
            ShowBoard( );
            return;
        }

        SyncVisibility( );
        NotifyChanged( );
    }

    internal static void SaveScreenInk( )
    {
        var current = screenInk;
        if (current is null || current.Count == 0)
        {
            return;
        }

        var path = Path.Join(App.DataPath, "screen", $"{DateTime.Now:yyyyMMdd-HHmmss}.isf");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        using var stream = File.Create(path);
        current.Save(stream);
    }

    private static void SyncVisibility( )
    {
        var showScreen = ScreenEnabled && !BoardShown && !PresentationShowing;
        if (showScreen && screenBar is null)
        {
            ShowScreenBar( );
        }
        else if (!showScreen && screenBar is not null)
        {
            screenBar.Close( );
        }
    }

    private static void ShowScreenBar( )
    {
        var reference = board is not null ? new WindowInteropHelper(board).Handle : PanelHandle;
        var bar = AnnotationBar.Open(AnnotationBarMode.Screen);
        screenBar = bar;
        bar.ExitRequested += (_, _) => ScreenEnabled = false;
        bar.Closed += (_, _) => OnScreenBarClosed(bar);
        bar.Fill(reference);

        if (screenInk is not null)
        {
            bar.UpdateLayout( );
            bar.Strokes = screenInk;
        }
    }

    private static void OnScreenBarClosed(AnnotationBar bar)
    {
        if (!ReferenceEquals(screenBar, bar))
        {
            return;
        }

        screenBar = null;
        screenInk = bar.Strokes;
        NotifyChanged( );
    }
}
