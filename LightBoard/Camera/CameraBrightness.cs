#if OPENCV
using System;
using System.Runtime.InteropServices;

using Windows.Win32;
using Windows.Win32.Media.DirectShow;
using Windows.Win32.Media.MediaFoundation;

namespace LightBoard;

/// <summary>
/// 亮度的驱动取值范围与当前原始值；IsEmpty 表示设备不提供亮度调节
/// </summary>
internal readonly record struct CameraBrightness(long Min, long Max, long Step, long Raw)
{
    public bool IsEmpty => Max <= Min;

    /// <summary>
    /// 原始值在范围内的占比，亮度滑块取 0-1
    /// </summary>
    public double Fraction => IsEmpty ? 0 : (double) (Raw - Min) / (Max - Min);

    /// <summary>
    /// 把 0-1 的滑块值换算成驱动原始值，按步长量化并夹紧
    /// </summary>
    public long ToRaw(double fraction)
    {
        if (IsEmpty)
        {
            return Raw;
        }

        var step = Math.Max(1, Step);
        var raw = Min + (long) Math.Round(Math.Clamp(fraction, 0, 1) * (Max - Min) / step) * step;
        return Math.Clamp(raw, Min, Max);
    }

    /// <summary>
    /// 以指定原始值复制一份；越界时保留探测到的当前值
    /// </summary>
    public CameraBrightness WithRaw(long raw)
    {
        return raw >= Min && raw <= Max ? this with { Raw = raw } : this;
    }
}

// 亮度范围出自设备的 IAMVideoProcAmp；MF 源读取器把它转发到同一台设备上
internal static class CameraBrightnesses
{
    /// <summary>
    /// 探测亮度范围与当前值；设备不提供该能力或查询失败时返回空值
    /// </summary>
    public static unsafe CameraBrightness Probe(IMFSourceReader reader)
    {
        try
        {
            var serviceGuid = Guid.Empty;
            var riid = typeof(IAMVideoProcAmp).GUID;
            reader.GetServiceForStream(
                unchecked((uint) MF_SOURCE_READER_CONSTANTS.MF_SOURCE_READER_MEDIASOURCE),
                &serviceGuid,
                &riid,
                out var pointer);
            if (pointer == null)
            {
                return default;
            }

            // GetObjectForIUnknown 自带一次引用，原始指针另需释放
            var procAmp = (IAMVideoProcAmp) Marshal.GetObjectForIUnknown((nint) pointer);
            Marshal.Release((nint) pointer);
            try
            {
                const int property = (int) VideoProcAmpProperty.VideoProcAmp_Brightness;
                procAmp.GetRange(property, out var min, out var max, out var step, out _, out _);
                procAmp.Get(property, out var raw, out _);
                return max > min ? new CameraBrightness(min, max, step, raw) : default;
            }
            finally
            {
                Marshal.ReleaseComObject(procAmp);
            }
        }
        catch (Exception e)
        {
            App.LogException(e);
            return default;
        }
    }
}
#endif
