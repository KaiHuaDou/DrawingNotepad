using System;
using System.IO;
using System.Text;
using System.Threading;

namespace LightBoard;

/// <summary>
/// 诊断日志与提示弹窗；日志目录依次尝试数据目录与 %TEMP%，均不可写时丢弃
/// </summary>
internal static partial class Log
{
    private static readonly Lock Gate = new( );
    private static bool resolved;

    public static string? ErrorFile => Folder is null ? null : Path.Join(Folder, "error.log");

    public static void Debug(string message)
    {
        Write("debug.log", message);
    }

    public static void Warning(string message)
    {
        Write("warning.log", message);
    }

    public static void Error(string message)
    {
        Write("error.log", message);
    }

    public static void Error(Exception e)
    {
        Write("error.log", Format(e));
    }

    public static string Format(Exception exception)
    {
        var builder = new StringBuilder( );
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current != exception)
            {
                builder.Append("--->\n");
            }

            builder.Append($"{current.GetType( ).Name} 0x{current.HResult:X8}\n");
            builder.Append($"{current.Message}\n");
            if (current.StackTrace is not null)
            {
                builder.Append($"{current.StackTrace}\n");
            }
        }

        return builder.ToString( ).TrimEnd( );
    }

    private static string? Folder
    {
        get
        {
            lock (Gate)
            {
                if (!resolved)
                {
                    field = Resolve( );
                    resolved = true;
                }

                return field;
            }
        }
    }

    private static void Write(string fileName, string message)
    {
        var folder = Folder;
        if (folder is null)
        {
            return;
        }

        lock (Gate)
        {
            try
            {
                File.AppendAllText(Path.Join(folder, fileName), $"\n[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}\n");
            }
            catch
            { } // 写盘失败忽略
        }
    }

    private static string? Resolve( )
    {
        var data = Path.Join(App.DataPath, "log");
        if (AppDataPaths.CanWriteDirectory(data))
        {
            return data;
        }

        var temp = Path.Join(Path.GetTempPath( ), "LightBoard", "log");
        return AppDataPaths.CanWriteDirectory(temp) ? temp : null;
    }
}
