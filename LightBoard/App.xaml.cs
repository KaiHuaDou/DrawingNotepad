using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

using Meziantou.Framework;
using Ookii.Dialogs.Wpf;
using Windows.Win32;

namespace LightBoard;

public partial class App : Application
{
    private static readonly Guid InstanceId = new("993ce5bb-78e7-4377-b74f-d1ee7f16e6fe");

    public static readonly string AppPath = Path.GetDirectoryName(Environment.ProcessPath)!;

    public static string DataPath { get; } = AppDataPaths.Resolve(AppPath);

    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            UseWritableTempDirectory( );

            using SingleInstance instance = new(InstanceId);
            instance.NewInstance += OnNewInstance;

            if (!instance.StartApplication( ))
            {
                // 首实例置前受 Windows 前台锁限制，由前台的第二实例放开权限
                PInvoke.AllowSetForegroundWindow(uint.MaxValue);
                instance.NotifyFirstInstance(args);
                return;
            }

            App app = new( );
            app.InitializeComponent( );
            app.Run( );
        }

        private static void OnNewInstance(object? o, SingleInstanceEventArgs e)
        {
            Current.Dispatcher.BeginInvoke(( ) =>
            {
                var window = Current.MainWindow as MainWindow;
                window?.Show( );
                window?.Activate( );
                if (e.Arguments.Length > 0 && !string.IsNullOrWhiteSpace(e.Arguments[0]))
                {
                    window?.RequestOpenFile(e.Arguments[0]);
                }
            });
        }
    }

    // %TEMP% 不可写时 Ookii TaskDialog 与文档渲染会失败，改用数据目录下的临时目录
    private static void UseWritableTempDirectory( )
    {
        if (AppDataPaths.CanWriteDirectory(Path.GetTempPath( )))
        {
            return;
        }

        var directory = Path.Join(DataPath, "temp");
        if (!AppDataPaths.CanWriteDirectory(directory))
        {
            return;
        }

        Environment.SetEnvironmentVariable("TMP", directory);
        Environment.SetEnvironmentVariable("TEMP", directory);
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
        LogMessage($"{e.GetType( ).Name} 0x{e.HResult:X8}\n{e.Message}\n{e.StackTrace}");
    }

    /// <summary>
    /// 追加一条诊断记录；写盘失败忽略
    /// </summary>
    public static void LogMessage(string message)
    {
        try
        {
            File.AppendAllText(Path.Join(DataPath, "error.log"), $"\nTime:{DateTime.Now:yyyy-MM-dd HH:mm:ss}\n{message}\n");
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
        BoardRecovery.Start( );
    }
}
