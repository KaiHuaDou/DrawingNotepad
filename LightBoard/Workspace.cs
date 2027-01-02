using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

using LightBoard.External;

namespace LightBoard;

// 窗口生命周期：侧边面板按可见条件显示，白板按需创建，屏幕批注与放映批注共用唯一的批注栏
internal static partial class Workspace
{
    private static SidePanel? panel;
    private static MainWindow? board;
    private static SettingsWindow? settingsWindow;
    private static bool exiting;

    public static event EventHandler? Changed;

    public static bool BoardShown => board is { IsVisible: true, WindowState: not WindowState.Minimized };

    public static bool PanelVisible => !BoardShown && !PresentationShowing && !ScreenEnabled;

    public static IntPtr TopmostAnchor => PanelHandle;

    private static IntPtr PanelHandle => panel is null ? IntPtr.Zero : new WindowInteropHelper(panel).Handle;

    internal static void Start(string[] args)
    {
        panel = new SidePanel( );
        panel.Show( );
        PresentationAnnotation.SetEnabled(true);

        if (FileArgument(args) is { } file)
        {
            OpenBoardFile(file);
        }
        else
        {
            switch (SettingsStore.Current.EffectiveStartupSurface)
            {
                case StartupSurface.Screen:
                    ScreenEnabled = true;
                    break;
                case StartupSurface.Panel:
                    break;
                default:
                    ShowBoard( );
                    break;
            }
        }

        NotifyChanged( );
    }

    public static void ToggleBoard( )
    {
        if (PresentationShowing || BoardShown)
        {
            return;
        }

        ShowBoard( );
    }

    public static void ShowBoard( )
    {
        EnsureBoard( );
        if (board!.WindowState == WindowState.Minimized)
        {
            board.WindowState = WindowState.Maximized;
        }

        board.Show( );
        board.Activate( );
        SyncVisibility( );
        NotifyChanged( );
    }

    public static void OpenSettings( )
    {
        if (settingsWindow?.IsLoaded == true)
        {
            settingsWindow.Activate( );
            return;
        }

        var boardShown = BoardShown;
        var window = new SettingsWindow
        {
            Owner = boardShown ? board : panel,
            WindowStartupLocation = boardShown ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen
        };
        settingsWindow = window;
        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(settingsWindow, window))
            {
                settingsWindow = null;
            }

            board?.ApplySettings( );
        };
        window.Show( );
    }

    public static void Activate(string[] args)
    {
        NativeMethods.RaiseTopmost(PanelHandle);

        if (PresentationShowing)
        {
            return;
        }

        if (FileArgument(args) is { } file)
        {
            OpenBoardFile(file);
        }
        else
        {
            ShowBoard( );
        }
    }

    // 延后到首帧之后，避免读盘与背景注册压在启动阶段
    private static void OpenBoardFile(string file)
    {
        ShowBoard( );
        Application.Current.Dispatcher.InvokeAsync(
            ( ) => board?.RequestOpenFile(file),
            DispatcherPriority.Background);
    }

    private static string? FileArgument(string[] args)
    {
        return args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]) ? args[0] : null;
    }

    private static void EnsureBoard( )
    {
        if (board is not null)
        {
            return;
        }

        board = new MainWindow( );
        Application.Current.MainWindow = board;
        board.Closed += OnBoardClosed;
        board.StateChanged += OnBoardStateChanged;
    }

    private static void NotifyChanged( )
    {
        Changed?.Invoke(null, EventArgs.Empty);
    }
}
