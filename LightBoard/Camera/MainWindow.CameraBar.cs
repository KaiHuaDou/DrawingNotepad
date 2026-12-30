#if OPENCV
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace LightBoard;

// 展台栏的设备、分辨率与亮度控件
public partial class MainWindow
{
    // 与 ToolSliderStyle 的 Thumb 宽度一致，用于换算触点对应的数值
    private const double CameraThumbSize = 24;

    private bool cameraBarUpdating;

    private CameraDevice? CurrentCameraDevice => cameraDeviceIndex >= 0 && cameraDeviceIndex < cameraDevices.Count
        ? cameraDevices[cameraDeviceIndex]
        : null;

    // 刷新设备清单与档位；重建列表会收起展开中的下拉框，只在设备集合变化或启动/换设备时调用
    private void UpdateCameraDevices(List<CameraDevice> devices, int index)
    {
        cameraDevices = devices;
        cameraDeviceIndex = Math.Clamp(index, 0, devices.Count - 1);

        cameraBarUpdating = true;
        try
        {
            CameraDeviceBox.ItemsSource = devices;
        }
        finally
        {
            cameraBarUpdating = false;
        }

        SyncCameraBarSelection( );
    }

    // 把当前设备、档位与亮度写回控件，视图回填期间不触发切换
    private void SyncCameraBarSelection( )
    {
        var device = CurrentCameraDevice;
        cameraBarUpdating = true;
        try
        {
            CameraDeviceBox.SelectedIndex = cameraDevices.Count > 0 ? cameraDeviceIndex : -1;
            CameraFormatBox.ItemsSource = device?.Formats ?? [];
            CameraFormatBox.SelectedItem = device is { } current ? MatchCameraFormat(current.Formats, cameraFormat) : null;
            CameraFormatBox.IsEnabled = !cameraOpening && device is { Formats.Length: > 0 };
        }
        finally
        {
            cameraBarUpdating = false;
        }

        ApplyCameraBrightness( );
    }

    // 换档或重进后设备可能换了档位表，按同尺寸优先匹配选中项
    private static CameraFormat? MatchCameraFormat(CameraFormat[] formats, CameraFormat format)
    {
        foreach (var candidate in formats)
        {
            if (candidate == format)
            {
                return candidate;
            }
        }

        foreach (var candidate in formats)
        {
            if (candidate.Width == format.Width && candidate.Height == format.Height)
            {
                return candidate;
            }
        }

        return formats.Length > 0 ? formats[0] : null;
    }

    private void ApplyCameraBrightness( )
    {
        var supported = !cameraBrightness.IsEmpty;
        cameraBarUpdating = true;
        try
        {
            CameraBrightnessSlider.IsEnabled = supported && !cameraOpening;
            if (supported)
            {
                CameraBrightnessSlider.Value = cameraBrightness.Fraction;
            }
        }
        finally
        {
            cameraBarUpdating = false;
        }

        ToolTipService.SetToolTip(CameraBrightnessSlider, supported ? null : "设备不支持亮度调节");
    }

    private async void CameraDeviceBoxSelectionChanged(object o, SelectionChangedEventArgs e)
    {
        if (cameraBarUpdating)
        {
            return;
        }

        var index = CameraDeviceBox.SelectedIndex;
        if (index < 0 || index == cameraDeviceIndex)
        {
            return;
        }

        await ConnectCameraAsync(index, starting: false);
    }

    // 下拉展开时轻量刷新设备清单，支持热插拔；当前设备走探测缓存，不重新开设备
    private async void CameraDeviceBoxDropDownOpened(object? o, EventArgs e)
    {
        if (cameraOpening)
        {
            return;
        }

        var index = cameraDeviceIndex;
        var devices = await Task.Run(( ) => CameraDevices.Enumerate(index));
        if (cameraOpening || index != cameraDeviceIndex || devices.Count == 0 || SameCameraDevices(devices))
        {
            return;
        }

        UpdateCameraDevices(devices, index);
    }

    private bool SameCameraDevices(List<CameraDevice> devices)
    {
        if (devices.Count != cameraDevices.Count)
        {
            return false;
        }

        for (var i = 0; i < devices.Count; i++)
        {
            if (devices[i].Index != cameraDevices[i].Index
                || !string.Equals(devices[i].Name, cameraDevices[i].Name, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private async void CameraFormatBoxSelectionChanged(object o, SelectionChangedEventArgs e)
    {
        if (cameraBarUpdating || CameraFormatBox.SelectedItem is not CameraFormat format)
        {
            return;
        }

        await ChangeCameraFormatAsync(format);
    }

    private void CameraBrightnessValueChanged(object o, RoutedPropertyChangedEventArgs<double> e)
    {
        if (cameraBarUpdating || camera is null || cameraBrightness.IsEmpty)
        {
            return;
        }

        camera.RequestBrightness(cameraBrightness.ToRaw(e.NewValue));
    }

    // 按下滑块本体交给原生 Thumb 拖动；按在轨道空白处跳到触点并捕获鼠标，触摸提升为鼠标事件后同一套生效
    private void CameraBrightnessPreviewMouseLeftButtonDown(object o, MouseButtonEventArgs e)
    {
        if (o is not Slider slider || !slider.IsEnabled)
        {
            return;
        }

        for (var element = e.OriginalSource as DependencyObject;
             element is not null && !ReferenceEquals(element, slider);
             element = VisualTreeHelper.GetParent(element))
        {
            if (element is Thumb)
            {
                return;
            }
        }

        slider.Value = CameraBrightnessAt(slider, e.GetPosition(slider).X);
        if (slider.CaptureMouse( ))
        {
            e.Handled = true;
        }
    }

    private void CameraBrightnessMouseMove(object o, MouseEventArgs e)
    {
        if (o is Slider slider
            && ReferenceEquals(Mouse.Captured, slider)
            && e.LeftButton == MouseButtonState.Pressed)
        {
            slider.Value = CameraBrightnessAt(slider, e.GetPosition(slider).X);
        }
    }

    private void CameraBrightnessPreviewMouseLeftButtonUp(object o, MouseButtonEventArgs e)
    {
        if (o is Slider slider && ReferenceEquals(Mouse.Captured, slider))
        {
            slider.ReleaseMouseCapture( );
            e.Handled = true;
        }
    }

    private static double CameraBrightnessAt(Slider slider, double x)
    {
        var span = slider.ActualWidth - CameraThumbSize;
        var ratio = span > 0 ? (x - CameraThumbSize / 2) / span : 0;
        return slider.Minimum + Math.Clamp(ratio, 0, 1) * (slider.Maximum - slider.Minimum);
    }

    // 采集线程回调：驱动拒绝亮度写入时禁掉滑块，避免继续无效操作
    private void OnCameraBrightnessRejected(CameraCapture source)
    {
        Dispatcher.BeginInvoke(( ) =>
        {
            if (!ReferenceEquals(camera, source))
            {
                return;
            }

            cameraBrightness = default;
            ApplyCameraBrightness( );
        });
    }

    // 同一设备换档必须先释放旧采流；失败按原档回滚
    private async Task ChangeCameraFormatAsync(CameraFormat format)
    {
        if (cameraOpening || camera is null || format == cameraFormat || CurrentCameraDevice is not { } device)
        {
            SyncCameraBarSelection( );
            return;
        }

        var generation = ++cameraGeneration;
        cameraOpening = true;
        SetCameraBarEnabled(false);
        ShowCameraTip("正在切换分辨率……");

        var previous = cameraFormat;
        try
        {
            StopCapture( );
            var opened = await OpenCameraAsync(device, format, generation);
            if (generation != cameraGeneration)
            {
                return;
            }

            if (opened)
            {
                SyncCameraBarSelection( );
                HideCameraTip( );
                return;
            }

            opened = await OpenCameraAsync(device, previous, generation);
            if (generation != cameraGeneration)
            {
                return;
            }

            if (opened)
            {
                SyncCameraBarSelection( );
                ShowCameraTip("无法切换到所选分辨率", autoHide: true);
                return;
            }

            StopVideo( );
            Log.ShowWarning("无法打开摄像头设备", "视频展台已关闭。");
        }
        finally
        {
            if (generation == cameraGeneration)
            {
                cameraOpening = false;
                SetCameraBarEnabled(true);
            }
        }
    }
}
#endif
