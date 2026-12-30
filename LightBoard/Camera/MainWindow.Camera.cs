#if OPENCV
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
#endif

namespace LightBoard;

public partial class MainWindow
{
#if OPENCV
    private CameraCapture? camera;
    private WriteableBitmap? cameraBitmap;
    private int cameraFrameId = -1;
    private int cameraAngle;
    private int cameraDeviceIndex;
    private bool cameraSubscribed;

    // 设备清单与当前选择：下拉框展开时刷新，当前设备走探测缓存
    private List<CameraDevice> cameraDevices = [];
    private CameraFormat cameraFormat;
    private CameraBrightness cameraBrightness;

    // 视频背景仅在至多一页上生效；拍照时该页冻结为照片背景，新页接续视频
    private Page? videoPage;

    // 视频画面在内容坐标中的区域，进入视频背景时取当前视口；画面随画布缩放平移
    private Rect videoArea;

    // 打开可能很慢：cameraOpening 期间禁用按钮；cameraGeneration 让切换走之后的迟到结果就地销毁
    private bool cameraOpening;
    private int cameraGeneration;
    private bool cameraFrozen;

    // 展台提示文字，null 即不显示；显隐由 SyncVideoOverlay 按当前页决定
    private string? cameraTip;
    private readonly DispatcherTimer cameraTipTimer = new( )
    {
        Interval = TimeSpan.FromSeconds(2.5)
    };

    // 覆盖层按钮不经 XAML 接线：nocv 构建里这些处理器不存在
    private void WireCameraOverlay( )
    {
        VideoMenuItem.Click += VideoMenuItemClick;
        CameraDeviceBox.SelectionChanged += CameraDeviceBoxSelectionChanged;
        CameraDeviceBox.DropDownOpened += CameraDeviceBoxDropDownOpened;
        CameraFormatBox.SelectionChanged += CameraFormatBoxSelectionChanged;
        CameraBrightnessSlider.ValueChanged += CameraBrightnessValueChanged;
        CameraBrightnessSlider.MouseMove += CameraBrightnessMouseMove;
        CameraBrightnessSlider.PreviewMouseLeftButtonDown += CameraBrightnessPreviewMouseLeftButtonDown;
        CameraBrightnessSlider.PreviewMouseLeftButtonUp += CameraBrightnessPreviewMouseLeftButtonUp;
        CameraRotateButton.Click += CameraRotateClick;
        CameraMirrorButton.Click += CameraMirrorClick;
        CameraFreezeButton.Click += CameraFreezeClick;
        CameraPhotoButton.Click += CameraPhotoClick;
        CameraSettingsButton.Click += CameraSettingsClick;
        CameraCloseButton.Click += CameraCloseClick;
        cameraTipTimer.Tick += (_, _) => HideCameraTip( );
    }

    // 提示跟随视频页显隐；autoHide 的提示数秒后自动消失
    private void ShowCameraTip(string text, bool autoHide = false)
    {
        cameraTip = text;
        if (autoHide)
        {
            cameraTipTimer.Stop( );
            cameraTipTimer.Start( );
        }
        else
        {
            cameraTipTimer.Stop( );
        }

        SyncVideoOverlay( );
    }

    private void HideCameraTip( )
    {
        cameraTip = null;
        cameraTipTimer.Stop( );
        SyncVideoOverlay( );
    }

    // 视频层只随当前页走；翻页、换背景或清板时同步背景页、提示与菜单勾选
    private void SyncVideoOverlay( )
    {
        if (videoPage is not null && !BoardState.Pages.Contains(videoPage))
        {
            videoPage = null;
            StopVideoStand( );
        }

        var onVideoPage = videoPage is not null && ReferenceEquals(BoardState.CurrentPage, videoPage);

        // 渲染节拍只在视频页订阅：其余页相机继续采集，但不驱动界面重绘
        if (onVideoPage && camera is not null)
        {
            SubscribeCameraRendering( );
        }
        else
        {
            UnsubscribeCameraRendering( );
        }

        CameraBar.Visibility = onVideoPage ? Visibility.Visible : Visibility.Collapsed;
        CameraTipText.Text = cameraTip ?? "";
        CameraTipText.Visibility = onVideoPage && cameraTip is not null ? Visibility.Visible : Visibility.Collapsed;

        // 视频页的文档背景位由视频画面占用
        var page = BoardState.CurrentPage;
        CanvasNext.SetDocumentPage(
            onVideoPage ? cameraBitmap : DocumentRegistry.Image(page.Background),
            onVideoPage ? videoArea : page.Background?.Box);

        // 菜单勾选表示展台开着，与当前页无关
        VideoMenuItem.IsChecked = videoPage is not null;
    }

    private async void StartVideoStand( )
    {
        if (cameraOpening)
        {
            return;
        }

        // 至多一页：视频背景随当前页走，换页时画面重新落在新页的视口内
        if (!ReferenceEquals(videoPage, BoardState.CurrentPage))
        {
            videoPage = BoardState.CurrentPage;
            videoArea = CanvasViewport.Capture(CanvasNext).Box;
        }

        UpdateCameraBarMargin( );
        SyncVideoOverlay( );

        if (camera is not null)
        {
            return;   // 相机已在运行，仅把视频背景挪到当前页
        }

        await ConnectCameraAsync(cameraDeviceIndex, starting: true);
    }

    // 启动与换设备共用：枚举清单后按目标设备的最佳档打开
    private async Task ConnectCameraAsync(int index, bool starting)
    {
        var generation = ++cameraGeneration;
        cameraOpening = true;
        SetCameraBarEnabled(false);
        ShowCameraTip(starting ? "正在连接设备……" : "正在切换设备……");

        try
        {
            var devices = await Task.Run(( ) => CameraDevices.Enumerate(index));
            if (generation != cameraGeneration)
            {
                return;   // 期间已切走，界面归新会话管
            }

            if (devices.Count == 0)
            {
                CameraConnectFailed(starting, "未找到摄像头设备");
                return;
            }

            index = Math.Clamp(index, 0, devices.Count - 1);
            var device = devices[index];

            var opened = await OpenCameraAsync(device, device.BestFormat, generation);
            if (generation != cameraGeneration)
            {
                return;
            }

            if (opened)
            {
                // 打开成功后才提交新的设备清单，失败时下拉框仍指向实际在用的设备
                UpdateCameraDevices(devices, index);
                HideCameraTip( );
                return;
            }

            CameraConnectFailed(starting, "无法打开摄像头设备");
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

    // 启动失败要退出展台；换设备失败保留原画面，只把下拉框恢复成实际在用的设备
    private void CameraConnectFailed(bool starting, string message)
    {
        if (starting)
        {
            StopVideo( );
            Log.ShowWarning(message);
            return;
        }

        ShowCameraTip(message, autoHide: true);
        SyncCameraBarSelection( );
    }

    private void StopCapture( )
    {
        UnsubscribeCameraRendering( );
        camera?.Dispose( );
        camera = null;
        cameraBitmap = null;
        cameraFrameId = -1;
        cameraBrightness = default;
    }

    private void StopVideoStand( )
    {
        cameraGeneration++;
        cameraOpening = false;
        StopCapture( );
        videoArea = Rect.Empty;
        CameraBar.Visibility = Visibility.Collapsed;
        cameraTip = null;
        SetCameraBarEnabled(true);
    }

    private void StopVideo( )
    {
        videoPage = null;
        StopVideoStand( );
        VideoMenuItem.IsChecked = false;
        SyncVideoOverlay( );
    }

    private void VideoMenuItemClick(object o, RoutedEventArgs e)
    {
        if (o is not MenuItem { IsChecked: bool isChecked })
        {
            return;
        }

        if (isChecked)
        {
            StartVideoStand( );
        }
        else
        {
            StopVideo( );
        }
    }

    // 展台工具栏恰在左侧工具栏上方：高度是本地尺寸，屏幕高度要乘倍率
    private void UpdateCameraBarMargin( )
    {
        CameraBar.Margin = new Thickness(
            LeftBorder.Margin.Left,
            0,
            0,
            EdgeHintGap(LeftBorder.ActualHeight, LeftBorder.Margin.Bottom, toolbarScale));
    }

    // 收起工具栏时展台栏整体滑出屏幕；宽度按实测值取，首次显示后 SizeChanged 再对齐一次
    private void SyncCameraBarOffset( )
    {
        var offset = CollapseExpandButton.IsChecked == true
            ? -(CameraBar.ActualWidth + CameraBar.Margin.Left)
            : 0;

        CameraBarTransform.BeginAnimation(TranslateTransform.XProperty, null);
        CameraBarTransform.X = offset;
    }

    // 打开期间控件统一开关；关闭按钮始终可用
    private void SetCameraBarEnabled(bool enabled)
    {
        CameraRotateButton.IsEnabled = enabled;
        CameraMirrorButton.IsEnabled = enabled;
        CameraFreezeButton.IsEnabled = enabled;
        CameraPhotoButton.IsEnabled = enabled;
        CameraSettingsButton.IsEnabled = enabled;
        CameraDeviceBox.IsEnabled = enabled && cameraDevices.Count > 0;
        CameraFormatBox.IsEnabled = enabled && CameraFormatBox.Items.Count > 0;
        CameraBrightnessSlider.IsEnabled = enabled && !cameraBrightness.IsEmpty;
    }

    // 冻结中换取向时用它让画面马上跟上
    private void BlitCamera( )
    {
        if (camera is not null && cameraBitmap is not null)
        {
            camera.BlitLatestTo(cameraBitmap, cameraAngle, CameraMirrorButton.IsChecked == true);
        }
    }

    // 渲染节拍写入最新帧；冻结、不在视频页或帧号未变时跳过（源 30 fps，显示器刷新率更高）
    private void CameraFrame(object? o, EventArgs e)
    {
        if (camera is null
            || cameraBitmap is null
            || cameraFrozen
            || !ReferenceEquals(BoardState.CurrentPage, videoPage))
        {
            return;
        }

        var id = camera.FrameId;
        if (id == cameraFrameId)
        {
            return;
        }

        cameraFrameId = id;
        BlitCamera( );
    }

    private void OnCameraStopped( )
    {
        Dispatcher.BeginInvoke(( ) =>
        {
            // 主动停机时采集线程同样会退出，迟到的通知不能动界面
            if (camera is null)
            {
                return;
            }

            StopVideo( );
            Log.ShowWarning("摄像头已断开", "视频展台已关闭。");
        });
    }

    private void SubscribeCameraRendering( )
    {
        if (cameraSubscribed)
        {
            return;
        }

        CompositionTarget.Rendering += CameraFrame;
        cameraSubscribed = true;
    }

    private void UnsubscribeCameraRendering( )
    {
        if (!cameraSubscribed)
        {
            return;
        }

        CompositionTarget.Rendering -= CameraFrame;
        cameraSubscribed = false;
    }
#endif
}
