using System;
using System.Text;
using System.Windows;

using Ookii.Dialogs.Wpf;

namespace LightBoard;

internal static partial class Log
{
    private const string CopySuccess = "已复制到剪贴板";
    private const string CopyFailed = "复制失败，请展开详细信息手动复制";

    public static void ShowInfo(string message, string? content = null)
    {
        Show(TaskDialogIcon.Information, message, content, null);
    }

    public static void ShowWarning(string message, string? content = null)
    {
        Show(TaskDialogIcon.Warning, message, content, null);
    }

    public static void ShowError(Exception exception, string message, string? advice = null)
    {
        var content = new StringBuilder(exception.Message);
        if (!string.IsNullOrEmpty(advice))
        {
            content.Append('\n').Append(advice);
        }

        content.Append('\n').Append(ErrorFile is { } file ? $"错误日志：{file}" : "错误日志写入失败");
        Show(TaskDialogIcon.Error, message, content.ToString( ), Format(exception));
    }

    private static void Show(TaskDialogIcon icon, string message, string? content, string? details)
    {
        var app = Application.Current;
        if (app is null)
        {
            return;
        }

        app.Dispatcher.Invoke(( ) =>
        {
            using TaskDialog dialog = new( )
            {
                WindowTitle = "轻白板",
                MainInstruction = message,
                MainIcon = icon,
                Content = content,
                ExpandedInformation = details,
                ExpandedControlText = "隐藏详细信息",
                CollapsedControlText = "显示详细信息",
                CenterParent = true,
            };

            if (details is not null)
            {
                dialog.Buttons.Add(new TaskDialogButton("复制错误信息"));
                dialog.ButtonClicked += DialogButtonClicked;
            }

            dialog.Buttons.Add(new TaskDialogButton(ButtonType.Ok));

            var owner = OwnerWindow(app);
            if (owner is null)
            {
                dialog.ShowDialog( );
            }
            else
            {
                dialog.ShowDialog(owner);
            }
        });
    }

    private static void DialogButtonClicked(object? o, TaskDialogItemClickedEventArgs e)
    {
        if (o is not TaskDialog dialog || e.Item is not TaskDialogButton { ButtonType: ButtonType.Custom })
        {
            return;
        }

        e.Cancel = true;
        dialog.Footer = Copy(dialog) ? CopySuccess : CopyFailed;
    }

    private static bool Copy(TaskDialog dialog)
    {
        try
        {
            Clipboard.SetDataObject(ClipboardText(dialog), true);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string ClipboardText(TaskDialog dialog)
    {
        var builder = new StringBuilder( );
        builder.AppendLine(dialog.MainInstruction);
        if (dialog.Content is { Length: > 0 } content)
        {
            builder.AppendLine(content);
        }

        if (dialog.ExpandedInformation is { Length: > 0 } details)
        {
            builder.AppendLine(details);
        }

        builder.Append($"版本：{BuildInfo.Version}，提交 {BuildInfo.Commit}，架构 {BuildInfo.Architecture}");
        return builder.ToString( );
    }

    private static Window? OwnerWindow(Application app)
    {
        foreach (Window window in app.Windows)
        {
            if (window.IsActive)
            {
                return window;
            }
        }

        return app.MainWindow;
    }
}
