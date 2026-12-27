using System;

namespace InkCanvasNext;

/// <summary>
/// 手写笔设备压力换算：WPF 将压力 p 映射为宽度倍率 1.5p + 0.25；
/// 设备压力 d 反解为 (d - 0.25) / 1.5，关闭设备压力时固定 0.5，结果限制到 [0, 1]
/// </summary>
internal static class DevicePressure
{
    internal static float Map(float pressure, bool useDevicePressure)
    {
        var target = useDevicePressure
            ? (pressure - 0.25f) / 1.5f
            : InkCanvasNext.DefaultPressure;

        return Math.Clamp(target, 0, 1);
    }
}
