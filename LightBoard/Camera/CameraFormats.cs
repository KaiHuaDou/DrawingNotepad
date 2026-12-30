#if OPENCV
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

using Windows.Win32;
using Windows.Win32.Media.MediaFoundation;

namespace LightBoard;

/// <summary>
/// 采集设备的原生画面档；Fps 为 0 表示设备未声明帧率
/// </summary>
internal readonly record struct CameraFormat(int Width, int Height, double Fps, bool Mjpg)
{
    public bool IsEmpty => Width <= 0 || Height <= 0;

    /// <summary>
    /// 分辨率下拉框的显示文本
    /// </summary>
    public string Label => Fps > 0 ? $"{Width} × {Height}  {Fps:0.##}fps" : $"{Width} × {Height}";
}

// 设备的原生媒体类型：按分辨率与帧率去重，同一档优先 MJPG
internal static class CameraFormats
{
    // MF_SOURCE_READER_FIRST_VIDEO_STREAM
    private const uint FirstVideoStream = 0xFFFF_FFFC;

    /// <summary>
    /// 同一分辨率与帧率只留一个档：MJPG 优先；结果按像素总数、帧率从高到低
    /// </summary>
    internal static CameraFormat[] Distinct(IEnumerable<CameraFormat> formats)
    {
        Dictionary<(int Width, int Height, double Fps), CameraFormat> best = [];
        foreach (var format in formats)
        {
            if (format.IsEmpty)
            {
                continue;
            }

            var key = (format.Width, format.Height, format.Fps);
            if (!best.TryGetValue(key, out var current) || IsBetter(format, current))
            {
                best[key] = format;
            }
        }

        return
        [
            .. best.Values
                .OrderByDescending(format => (long) format.Width * format.Height)
                .ThenByDescending(format => format.Fps)
                .ThenByDescending(format => format.Width)
        ];
    }

    /// <summary>
    /// 每个分辨率只留最高帧率档；结果保持分辨率与帧率从高到低
    /// </summary>
    internal static CameraFormat[] HighestFpsOnly(IEnumerable<CameraFormat> formats)
    {
        HashSet<(int Width, int Height)> seen = [];
        List<CameraFormat> result = [];
        foreach (var format in Distinct(formats))
        {
            // Distinct 已按帧率从高到低排序，同分辨率首次出现即最高帧率
            if (seen.Add((format.Width, format.Height)))
            {
                result.Add(format);
            }
        }

        return [.. result];
    }

    /// <summary>
    /// 源读取器声明的全部画面档，无视频流时返回空表
    /// </summary>
    internal static CameraFormat[] All(IMFSourceReader reader)
    {
        List<CameraFormat> formats = [];
        for (uint index = 0; ; index++)
        {
            if (!TryGetType(reader, index, out var type))
            {
                return Distinct(formats);
            }

            try
            {
                formats.Add(Read(type));
            }
            catch (COMException)
            {
                // 类型缺少尺寸或帧率属性：跳过
            }
            finally
            {
                Marshal.ReleaseComObject(type);
            }
        }
    }

    // 枚举到头时 GetNativeMediaType 以 MF_E_NO_MORE_TYPES 抛错
    private static bool TryGetType(IMFSourceReader reader, uint index, out IMFMediaType type)
    {
        try
        {
            reader.GetNativeMediaType(FirstVideoStream, index, out type);
            return true;
        }
        catch (COMException)
        {
            type = null!;
            return false;
        }
    }

    // MF_MT_FRAME_SIZE 与 MF_MT_FRAME_RATE 都是高 32 位分子、低 32 位分母的打包值
    private static unsafe CameraFormat Read(IMFMediaType type)
    {
        var sizeKey = PInvoke.MF_MT_FRAME_SIZE;
        type.GetUINT64(&sizeKey, out var size);

        var rateKey = PInvoke.MF_MT_FRAME_RATE;
        type.GetUINT64(&rateKey, out var rate);

        var subtypeKey = PInvoke.MF_MT_SUBTYPE;
        Guid subtype;
        type.GetGUID(&subtypeKey, &subtype);

        var denominator = (uint) (rate & 0xFFFF_FFFF);
        return new CameraFormat(
            (int) (size >> 32),
            (int) (size & 0xFFFF_FFFF),
            denominator == 0 ? 0 : (double) (uint) (rate >> 32) / denominator,
            subtype == PInvoke.MFVideoFormat_MJPG);
    }

    private static bool IsBetter(CameraFormat candidate, CameraFormat current)
    {
        if (current.IsEmpty)
        {
            return true;
        }

        var candidatePixels = (long) candidate.Width * candidate.Height;
        var currentPixels = (long) current.Width * current.Height;
        if (candidatePixels != currentPixels)
        {
            return candidatePixels > currentPixels;
        }

        // 同一尺寸下 MJPG 的码率更低，往往还有更高的帧率档
        if (candidate.Mjpg != current.Mjpg)
        {
            return candidate.Mjpg;
        }

        return candidate.Fps > current.Fps;
    }
}
#endif
