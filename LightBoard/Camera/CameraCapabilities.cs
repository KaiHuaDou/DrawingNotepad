#if OPENCV
using System;
using System.Runtime.InteropServices;

using Windows.Win32;
using Windows.Win32.Media.MediaFoundation;

namespace LightBoard;

/// <summary>
/// 设备在空闲时探测到能力：画面档与亮度范围
/// </summary>
internal readonly record struct CameraCapabilities(CameraFormat[] Formats, CameraBrightness Brightness)
{
    public static CameraCapabilities Empty => new([], default);

    /// <summary>
    /// 激活一次设备取全部能力；探测失败时返回空能力
    /// </summary>
    public static unsafe CameraCapabilities Probe(IMFActivate_unmanaged* activate)
    {
        try
        {
            var pointer = activate->ActivateObject(typeof(IMFMediaSource).GUID);
            if (pointer is null)
            {
                return Empty;
            }

            // GetObjectForIUnknown 自带一次引用，原始指针另需释放
            var source = (IMFMediaSource) Marshal.GetObjectForIUnknown((nint) pointer);
            Marshal.Release((nint) pointer);

            try
            {
                if (PInvoke.MFCreateSourceReaderFromMediaSource(source, null, out var reader).Failed)
                {
                    return Empty;
                }

                try
                {
                    return new CameraCapabilities(CameraFormats.All(reader), CameraBrightnesses.Probe(reader));
                }
                finally
                {
                    Marshal.ReleaseComObject(reader);
                }
            }
            finally
            {
                Marshal.ReleaseComObject(source);
            }
        }
        catch (Exception e)
        {
            App.LogException(e);
            return Empty;
        }
    }
}
#endif
