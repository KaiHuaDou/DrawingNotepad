#if OPENCV
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

using Windows.Win32;
using Windows.Win32.Media.MediaFoundation;

namespace LightBoard;

/// <summary>
/// 采集设备：枚举下标（OpenCV 按同一顺序开设备）、显示名与空闲时探测到的能力
/// </summary>
internal readonly record struct CameraDevice(int Index, string Name, CameraFormat[] Formats, CameraBrightness Brightness)
{
    public CameraFormat BestFormat => Formats.Length > 0 ? Formats[0] : default;
}

// 视频采集设备清单：顺序与 OpenCV 的 MSMF 后端设备索引一致（两者同出 MFEnumDeviceSources）
// 失败时返回空表，调用方按无设备处理
internal static class CameraDevices
{
    // MF_VERSION = MF_SDK_VERSION 0x0002 << 16 | MF_API_VERSION 0x0070；MFSTARTUP_LITE 等价 MFSTARTUP_NOSOCKET
    private const uint MfVersion = 0x00020070;
    private const uint MfStartupLite = 0x00000001;

    // 设备名 → 能力：设备被本进程占用时重测会失败，重进时直接用上次结果
    private static readonly Dictionary<string, CameraCapabilities> Known = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>
    /// 枚举设备，只探测 <paramref name="preferred"/> 指向的那一台；其余用上次探测的结果
    /// </summary>
    public static List<CameraDevice> Enumerate(int preferred)
    {
        List<CameraDevice> devices = [];
        unsafe
        {
            IMFAttributes? attributes = null;
            IMFActivate_unmanaged** sources = null;
            var deviceCount = 0;
            var released = 0;
            try
            {
                PInvoke.MFStartup(MfVersion, MfStartupLite).ThrowOnFailure( );

                PInvoke.MFCreateAttributes(out var created, 1).ThrowOnFailure( );
                attributes = created;
                created.SetGUID(PInvoke.MF_DEVSOURCE_ATTRIBUTE_SOURCE_TYPE, PInvoke.MF_DEVSOURCE_ATTRIBUTE_SOURCE_TYPE_VIDCAP_GUID);
                PInvoke.MFEnumDeviceSources(created, out sources, out var count).ThrowOnFailure( );

                deviceCount = (int) count;
                var selected = deviceCount > 0 ? Math.Clamp(preferred, 0, deviceCount - 1) : -1;

                for (var i = 0; i < deviceCount; i++)
                {
                    var source = sources[i];
                    try
                    {
                        source->GetAllocatedString(PInvoke.MF_DEVSOURCE_ATTRIBUTE_FRIENDLY_NAME, out var name, out _);
                        var nameText = name.Value is null ? "" : name.ToString( );
                        Marshal.FreeCoTaskMem((nint) name.Value);

                        // 表长必须与设备数一致：OpenCV 按同一次枚举的下标开设备，跳过空名会让两者错位
                        var deviceName = nameText.Length > 0 ? nameText : $"摄像头 {i + 1}";
                        var capabilities = i == selected
                            ? Probe(deviceName, source)
                            : Known.GetValueOrDefault(deviceName, CameraCapabilities.Empty);
                        var formats = SettingsStore.Current.EffectiveCameraHighestFpsOnly
                            ? CameraFormats.HighestFpsOnly(capabilities.Formats)
                            : capabilities.Formats;
                        devices.Add(new CameraDevice(i, deviceName, formats, capabilities.Brightness));
                    }
                    finally
                    {
                        source->Release( );
                        released = i + 1;
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error(e);
            }
            finally
            {
                // 中途失败时释放尚未处理到的设备与枚举数组，否则每次失败都留下 COM 对象
                if (sources is not null)
                {
                    for (var i = released; i < deviceCount; i++)
                    {
                        if (sources[i] is not null)
                        {
                            sources[i]->Release( );
                        }
                    }

                    Marshal.FreeCoTaskMem((nint) sources);
                }

                if (attributes is not null)
                {
                    Marshal.ReleaseComObject(attributes);
                }

                PInvoke.MFShutdown( );
            }
        }

        return devices;
    }

    private static unsafe CameraCapabilities Probe(string name, IMFActivate_unmanaged* source)
    {
        if (Known.TryGetValue(name, out var known))
        {
            return known;
        }

        var capabilities = CameraCapabilities.Probe(source);
        if (capabilities.Formats.Length > 0)
        {
            Known[name] = capabilities;
        }

        return capabilities;
    }
}
#endif
