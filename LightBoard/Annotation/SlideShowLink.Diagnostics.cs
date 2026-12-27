using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace LightBoard;

// 放映连接的诊断记录：轮询重试期间相同问题只记一次
internal sealed partial class SlideShowLink
{
    private const int CallRejected = unchecked((int) 0x80010001);
    private const int RetryLater = unchecked((int) 0x8001010A);

    // 连接失败对外是静默的：PowerPoint 在跑却连不上时留一条记录，便于定位
    private void ReportMiss(PowerPointLookup lookup)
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
        catch (InvalidOperationException e)
        {
            Note($"读取 PowerPoint 进程失败：{e.Message}（0x{e.HResult:X8}）");
            return;
        }

        reportedMiss = true;

        if (lookup.Failure is not null)
        {
            Note($"PowerPoint 正在运行，但连接失败：{lookup.Failure}");
        }
        else if (lookup.RunningObjects < 0)
        {
            Note("PowerPoint 正在运行，但无法读取运行对象表");
        }
        else
        {
            Note($"PowerPoint 正在运行，但运行对象表里没有可连接的条目（共 {lookup.RunningObjects} 个条目）");
        }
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
            Note($"{message}：{e.Message}（0x{e.HResult:X8}）");
        }
    }
}
