using System;
using System.Diagnostics;
using System.Windows.Threading;

namespace LightBoard;

internal sealed partial class DebugVisual
{
    // 运行时指标采样周期：进程内存与 GC 计数器读取代价较高，低于此间隔沿用上次快照
    private const double RuntimeSampleIntervalMs = 500;

    private readonly Process process = Process.GetCurrentProcess( );
    private long runtimeSampleTimestamp;
    private RuntimeStatus lastRuntime;
    private long dispatcherProbeTimestamp;
    private double dispatcherLatency;

    // 按固定周期抓取运行时快照；两次采样间隔同时用于换算分配速率
    private RuntimeStatus SampleRuntime( )
    {
        var now = Stopwatch.GetTimestamp( );
        var elapsed = (now - runtimeSampleTimestamp) * 1000.0 / Stopwatch.Frequency;
        if (elapsed < RuntimeSampleIntervalMs)
        {
            return lastRuntime;
        }

        runtimeSampleTimestamp = now;

        // Background 优先级的空工作项从入队到执行的耗时，即 Dispatcher 当前队列积压时长
        dispatcherProbeTimestamp = Stopwatch.GetTimestamp( );
        Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(MeasureDispatcherLatency));

        process.Refresh( );
        var info = GC.GetGCMemoryInfo( );
        var allocated = GC.GetTotalAllocatedBytes(false);
        var rate = lastRuntime.Allocated > 0
            ? (allocated - lastRuntime.Allocated) / (elapsed / 1000.0) / (1024.0 * 1024.0)
            : 0;
        var pause = info.PauseDurations.Length > 0 ? info.PauseDurations[0].TotalMilliseconds : 0;
        return new(
            GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2),
            GC.GetTotalMemory(false), info.TotalCommittedBytes, allocated, rate, pause, info.PauseTimePercentage,
            process.WorkingSet64, process.PrivateMemorySize64, process.PeakWorkingSet64,
            Environment.CurrentManagedThreadId, dispatcherLatency);
    }

    private void MeasureDispatcherLatency( )
    {
        dispatcherLatency = (Stopwatch.GetTimestamp( ) - dispatcherProbeTimestamp) * 1000.0 / Stopwatch.Frequency;
    }

    private static StatusGroup[] BuildRuntime(RuntimeStatus runtime)
    {
        return
        [
            new("GC", [
                new("Gen0/1/2", $"{runtime.Gen0} / {runtime.Gen1} / {runtime.Gen2}"),
                new("托管堆", FormatBytes(runtime.ManagedHeap)),
                new("已分配", FormatBytes(runtime.Allocated)),
                new("分配速率", $"{runtime.AllocatedRate:0.0} MB/s"),
                new("最近暂停", $"{runtime.LastPause:0.0} ms"),
                new("暂停占比", $"{runtime.PausePercentage:0.0}%"),
            ]),
            new("内存", [
                new("工作集", FormatBytes(runtime.WorkingSet)),
                new("私有", FormatBytes(runtime.Private)),
                new("峰值工作集", FormatBytes(runtime.PeakWorkingSet)),
                new("GC 提交", FormatBytes(runtime.Committed)),
            ]),
            new("Dispatcher", [
                new("线程", $"{runtime.ThreadId}"),
                new("队列延迟", $"{runtime.Latency:0.0} ms"),
            ]),
        ];
    }

    private static string FormatBytes(long bytes)
    {
        const double Mb = 1024.0 * 1024;
        const double Gb = Mb * 1024;
        return bytes >= Gb ? $"{bytes / Gb:0.00} GB" : $"{bytes / Mb:0.0} MB";
    }

    private readonly record struct RuntimeStatus(
        int Gen0, int Gen1, int Gen2,
        long ManagedHeap, long Committed, long Allocated, double AllocatedRate, double LastPause, double PausePercentage,
        long WorkingSet, long Private, long PeakWorkingSet,
        int ThreadId, double Latency);
}
