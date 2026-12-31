using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

using Meziantou.Framework;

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
            Log.Error(ex);
        }

        base.OnExit(e);
    }

    private void AppDispatcherUnhandledException(object o, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error(e.Exception);

        BoardRecovery.SaveNow( );

        try
        {
            Log.ShowError(e.Exception, "程序遇到错误，即将关闭", "墨迹已备份。");
        }
        catch (Exception dialogException)
        {
            // 异常处理中弹窗再失败会直接终止进程，只能记录
            Log.Error(dialogException);
        }

        Current.Shutdown(1);
    }

    private void AppStartup(object o, StartupEventArgs e)
    {
        SettingsStore.Load( );
        BoardRecovery.Start( );
    }
}
