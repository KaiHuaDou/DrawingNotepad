using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

using Ookii.Dialogs.Wpf;

using SingleInstanceCore;

namespace LightBoard;

public partial class App : Application, ISingleInstance
{
    public static readonly string AppPath = Path.GetDirectoryName(Environment.ProcessPath)!;

    public static string? PendingOpen { get; set; }

    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            UseWritableTempDirectory( );

            if (args?.Length > 0 && !string.IsNullOrWhiteSpace(args[0]))
            {
                PendingOpen = args[0];
            }

            App app = new( );
            app.InitializeComponent( );
            app.Run( );
            SingleInstance.Cleanup( );
        }
    }

    // %TEMP% 不可写时 Ookii TaskDialog 与文档渲染会失败，改用程序目录下的临时目录
    private static void UseWritableTempDirectory( )
    {
        if (CanWrite(Path.GetTempPath( )))
        {
            return;
        }

        var directory = Path.Join(AppPath, "temp");
        if (!CanWrite(directory))
        {
            return;
        }

        Environment.SetEnvironmentVariable("TMP", directory);
        Environment.SetEnvironmentVariable("TEMP", directory);
    }

    private static bool CanWrite(string directory)
    {
        var file = Path.Join(directory, Path.GetRandomFileName( ));
        try
        {
            Directory.CreateDirectory(directory);
            using FileStream stream = new(file, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
        finally
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            ScreenAnnotation.Save( );
        }
        catch (Exception ex)
        {
            LogException(ex);
        }

        base.OnExit(e);
    }

    public static void LogException(Exception e)
    {
        LogMessage($"{e.Message}\n{e.StackTrace}");
    }

    /// <summary>
    /// 追加一条诊断记录；写盘失败忽略
    /// </summary>
    public static void LogMessage(string message)
    {
        try
        {
            File.AppendAllText(Path.Join(AppPath, "error.log"), $"\nTime:{DateTime.Now:yyyy-MM-dd HH:mm:ss}\n{message}\n");
        }
        catch { }
    }

    public static void ShowDetailedInfo(string message, string content, string details)
    {
        using TaskDialog dialog = new( )
        {
            WindowTitle = "轻白板",
            MainInstruction = message,
            MainIcon = TaskDialogIcon.Warning,
            Content = content,
            ExpandedInformation = details,
        };
        var copyButton = new TaskDialogButton("复制信息");
        dialog.Buttons.Add(copyButton);
        dialog.Buttons.Add(new TaskDialogButton(ButtonType.Ok));
        var result = dialog.ShowDialog( );
        if (result == copyButton)
        {
            SetClipboard(details);
        }
    }

    public static void ShowException(Exception e, string message)
    {
        Current.Dispatcher.Invoke(( ) =>
        {
            var details = $"{e.Message}\n{e.StackTrace}";
            using TaskDialog dialog = new( )
            {
                WindowTitle = "轻白板",
                MainInstruction = "程序出现错误",
                MainIcon = TaskDialogIcon.Error,
                Content = message,
                ExpandedInformation = details,
            };
            var copyButton = new TaskDialogButton("复制错误信息");
            dialog.Buttons.Add(copyButton);
            dialog.Buttons.Add(new TaskDialogButton(ButtonType.Ok));
            var result = dialog.ShowDialog( );
            if (result == copyButton)
            {
                SetClipboard(details);
            }
        });
    }

    public static void ShowInfo(string message, string? content = null)
    {
        Current.Dispatcher.Invoke(( ) =>
        {
            using TaskDialog dialog = new( )
            {
                WindowTitle = "轻白板",
                MainInstruction = message,
                MainIcon = TaskDialogIcon.Information,
                Content = content ?? message,
            };
            dialog.Buttons.Add(new TaskDialogButton(ButtonType.Ok));
            dialog.ShowDialog( );
        });
    }

    // SingleInstanceCore 发布的是 Environment.GetCommandLineArgs() 全量数组
    // args[0] 是程序自身路径，args[1] 才是第一个参数
    public void OnInstanceInvoked(string[] args)
    {
        // 回调在 IPC 线程：打开文件可能读盘并弹确认框，不能阻塞它
        Current.Dispatcher.BeginInvoke(( ) =>
        {
            Current.MainWindow.Show( );
            Current.MainWindow.Activate( );
            if (args?.Length > 1 && !string.IsNullOrWhiteSpace(args[1]))
            {
                (Current.MainWindow as MainWindow)!.RequestOpenFile(args[1]);
            }
        });
    }

    // 调用方都在 UI 线程
    private static void SetClipboard(string details)
    {
        try
        {
            Clipboard.Clear( );
            Clipboard.SetDataObject(details, true);
        }
        catch { }
    }

    private void AppDispatcherUnhandledException(object o, DispatcherUnhandledExceptionEventArgs e)
    {
        LogException(e.Exception);

        BoardRecovery.SaveNow( );

        try
        {
            ShowException(e.Exception, "程序即将关闭。错误日志已记录。墨迹已备份。");
        }
        catch (Exception dialogException)
        {
            // 异常处理中弹窗再失败会直接终止进程，只能记录
            LogException(dialogException);
        }

        Current.Shutdown(1);
    }

    private void AppStartup(object o, StartupEventArgs e)
    {
        SettingsStore.Load( );

        if (!this.InitializeAsFirstInstance("LightBoardInstanceInvariantVersion"))
        {
            // 已有实例接管：文件参数已由 SignalFirstInstance 发布给第一实例。TinyIpc 的
            // PublishAsync 是 Task.Run 后台写共享内存且任务被丢弃，第二实例必须存活到写入
            // 完成，否则消息丢失、文件打不开——主窗口由 StartupUri 照常构造，恰为写入留出
            // 时间窗，不要在此提前退出或清 StartupUri。只清掉待打开文件，避免构造中读文件。
            PendingOpen = null;
            Current.Shutdown( );
            return;
        }

        BoardRecovery.Start( );
    }
}
