using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace InkCanvasNext;

/// <summary>
/// 支持绘制、擦除、选择、形状、高亮等模式的墨迹画布控件
/// </summary>
public partial class InkCanvasNext : UserControl
{
    private RawInputBridge? rawBridge;

    private readonly SelectionController selection;
    private readonly SelectionVisual selectionVisual;

    internal InkPresenter InkHost { get; private set; } = null!;

    internal LaserPen Laser { get; private set; }

    /// <summary>
    /// 供 XAML 创建控件；画布尺寸与初始视图取主屏派生默认值，可用 CanvasSize、OffsetX 与 OffsetY 覆盖
    /// </summary>
    public InkCanvasNext( )
        : this(
            new Size(4 * SystemParameters.PrimaryScreenWidth, 16 * SystemParameters.PrimaryScreenHeight),
            new Point(1.5 * SystemParameters.PrimaryScreenWidth, 1.5 * SystemParameters.PrimaryScreenHeight))
    {
    }

    /// <summary>
    /// 初始化 InkCanvasNext 控件并装配内部画布与选择控制器
    /// </summary>
    /// <param name="canvasSize">内层墨迹画布尺寸；文档背景页定位在此画布内</param>
    /// <param name="initialOffset">初始视口左上角相对内容原点的偏移（视口单位）</param>
    /// <param name="options">构造期选项；为 null 时取默认值</param>
    public InkCanvasNext(Size canvasSize, Point initialOffset, InkCanvasNextOptions? options = null)
    {
        InitializeComponent( );
        InitializeCommands( );

        this.options = options ?? new( );
        CreateInkHost( );

        history = new RingBuffer<IHistoryChange>(this.options.MaxHistoryCount);

        InkHost.Width = canvasSize.Width;
        InkHost.Height = canvasSize.Height;
        CanvasGrid.Width = canvasSize.Width;
        CanvasGrid.Height = canvasSize.Height;

        eraserLayer = new VisualCanvas { IsHitTestVisible = false };
        Panel.SetZIndex(eraserLayer, 1);
        RootGrid.Children.Add(eraserLayer);
        Eraser = new Eraser(this, eraserLayer, this.options.Eraser);
        EraserDiameter = this.options.Eraser.Diameter;

        lineEraserLayer = new VisualCanvas { IsHitTestVisible = false };
        Panel.SetZIndex(lineEraserLayer, 65);
        RootGrid.Children.Add(lineEraserLayer);
        lineEraserVisual = new DrawingVisual( );
        lineEraserLayer.AddVisual(lineEraserVisual);

        MousePointer = new SyntheticTouchDevice(this, SyntheticTouchDevice.MouseId);
        PenPointer = new SyntheticTouchDevice(this, SyntheticTouchDevice.PenId);
        penCursor = new PenCursor(PenCursorMark, PenCursorOffset);

        selectionVisual = new SelectionVisual(SelectionLayer, canvasSize);
        selection = new SelectionController(this, selectionVisual);
        Laser = new LaserPen(CanvasGrid, this.options.LaserLifetime);

        DrawingAttributes = new DrawingAttributesNext { DrawingAttributes = PenAttributes };

        InkHost.Strokes.StrokesChanged += OnStrokesChanged;

        Strokes = InkHost.Strokes;

        CurrentView = new View(1.0, initialOffset.X, initialOffset.Y);

        edgeScrollTimer.Interval = TimeSpan.FromMilliseconds(EdgeScrollTickMilliseconds);
        edgeScrollTimer.Tick += EdgeScrollTick;

        Unloaded += InkCanvasNextUnloaded;
        Loaded += InkCanvasNextLoaded;
    }

    private void InkCanvasNextLoaded(object o, RoutedEventArgs e)
    {
        HookPenCursorWindow( );
        RawInputBridge.EnabledChanged += RawInputBridgeEnabledChanged;
        SyncRawBridge( );
    }

    private void InkCanvasNextUnloaded(object o, RoutedEventArgs e)
    {
        RawInputBridge.EnabledChanged -= RawInputBridgeEnabledChanged;
        rawBridge?.Dispose( );
        rawBridge = null;
        UnhookPenCursorWindow( );
        ResetTouchState( );
        Laser.Clear( );
        UnhookViewChangedFrame( );
    }

    private void RawInputBridgeEnabledChanged(object? o, EventArgs e)
    {
        SyncRawBridge( );
    }

    private void SyncRawBridge( )
    {
        rawBridge?.Dispose( );
        rawBridge = null;
        if (RawInputBridge.Enabled
            && IsLoaded
            && ActualWidth > 0
            && ActualHeight > 0
            && Window.GetWindow(this) is not null)
        {
            rawBridge = RawInputBridge.TryStart(this);
        }
    }

    // 内层元素不写进 XAML：x:Class 与命名空间同名，XAML 编译器生成的元素类型引用在类内无法解析
    private void CreateInkHost( )
    {
        InkHost = new InkPresenter
        {
            Child = multiTouchCanvas,
            ClipToBounds = true
        };

        Stylus.SetIsPressAndHoldEnabled(InkHost, false);
        Stylus.SetIsFlicksEnabled(InkHost, false);
        Stylus.SetIsTapFeedbackEnabled(InkHost, false);
        Stylus.SetIsTouchFeedbackEnabled(InkHost, false);
        Panel.SetZIndex(InkHost, 36); // 与 XAML 的 SelectionLayer(37)、ShapePreviewLayer(38) 衔接
        InkHost.LostTouchCapture += CanvasLostTouchCapture;
        InkHost.PreviewMouseDown += CanvasPreviewMouseDown;
        InkHost.PreviewMouseMove += CanvasPreviewMouseMove;
        InkHost.PreviewMouseUp += CanvasPreviewMouseUp;
        InkHost.PreviewTouchDown += CanvasPreviewTouchDown;
        InkHost.PreviewTouchMove += CanvasPreviewTouchMove;
        InkHost.PreviewTouchUp += CanvasPreviewTouchUp;
        InkHost.TouchLeave += CanvasTouchLeave;
        InkHost.PreviewStylusDown += CanvasPreviewStylusDown;
        InkHost.PreviewStylusMove += CanvasPreviewStylusMove;
        InkHost.PreviewStylusUp += CanvasPreviewStylusUp;
        InkHost.PreviewStylusInRange += CanvasPreviewStylusInRange;
        InkHost.PreviewStylusOutOfRange += CanvasPreviewStylusOutOfRange;
        InkHost.PreviewStylusInAirMove += CanvasPreviewStylusInAirMove;
        InkHost.PreviewStylusButtonDown += CanvasPreviewStylusButtonDown;
        InkHost.PreviewStylusButtonUp += CanvasPreviewStylusButtonUp;
        InkHost.LostStylusCapture += CanvasLostStylusCapture;
        InkHost.LostMouseCapture += CanvasLostMouseCapture;
        CanvasGrid.Children.Insert(1, InkHost);
    }

    /// <summary>
    /// 协作对象回调用
    /// </summary>
    internal void RaiseSelectionChanged( )
    {
        SelectionChanged?.Invoke(this, EventArgs.Empty);

        // 选区变化决定删除、剪切、复制的可用性，命令的 CanExecute 要跟着重算
        CommandManager.InvalidateRequerySuggested( );
    }

    internal void RaiseViewOrSelectionChanged( )
    {
        // 手势中每帧都会走到这里：边缘提示要遍历全画布笔画，留到手势结束补一次
        if (!HasSession)
        {
            UpdateEdgeHints( );
        }

        // 宿主的选区工具栏定位要做跨视觉树坐标变换，按帧合并避免每个触摸报文都同步执行
        RequestViewChangedFrame( );
    }

    /// <summary>
    /// 把选区包围盒（内容坐标）变换到 <paramref name="relativeTo"/> 坐标系返回；无选区或不可用返回 null
    /// 用于选区工具栏跟随定位
    /// </summary>
    public Rect? GetSelectionScreenBounds(Visual relativeTo)
    {
        var bounds = selection.Bounds;
        if (bounds.IsEmpty)
        {
            return null;
        }

        try
        {
            var transform = InkHost.TransformToVisual(relativeTo);
            return new Rect(transform.Transform(bounds.TopLeft), transform.Transform(bounds.BottomRight));
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// 返回画布当前可见视口在 <paramref name="relativeTo"/> 坐标系下的矩形；
    /// 用于选区工具栏的可见性判断与位置夹紧
    /// </summary>
    public Rect? GetCanvasViewportBounds(UIElement relativeTo)
    {
        try
        {
            var topLeft = ViewportHost.TranslatePoint(new Point(0, 0), relativeTo);
            var bottomRight = ViewportHost.TranslatePoint(
                new Point(ViewportHost.ActualWidth, ViewportHost.ActualHeight),
                relativeTo);
            return new Rect(topLeft, bottomRight);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static object CoerceStrokes(DependencyObject d, object value)
    {
        return value ?? new StrokeCollection( );
    }

    partial void OnIsReadOnlyChanged(bool oldValue, bool newValue)
    {
        ResetTouchState( );
        Laser.Clear( );
        ApplyEditingMode(DrawingAttributes.Mode);
    }

    partial void OnUseDefaultCommandsChanged(bool oldValue, bool newValue)
    {
        Focusable = newValue;
    }

    private static void OnStrokesPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        (d as InkCanvasNext)?.ApplyStrokes((StrokeCollection) e.NewValue, e.OldValue as StrokeCollection);
    }

    private void ApplyEditingMode(InkCanvasNextMode mode)
    {
        if (HasSession)
        {
            // 手势接管期间切换工具：放弃进行中的形状，工具擦会话结算并释放橡皮
            CancelShapes( );
            if (Snapshot.Stamp == StampAction.None)
            {
                foreach (var session in sessions.Snapshot( ))
                {
                    session.ClearStampArmed( );
                }
            }

            var nonErase = mode is not (InkCanvasNextMode.EraseArea or InkCanvasNextMode.EraseStroke);
            if (nonErase)
            {
                foreach (var session in sessions.Snapshot( ))
                {
                    if (session.Position.IsToolErase)
                    {
                        ApplyEdge(session, EdgeId.ToolChanged);
                    }
                }
            }

            UpdateErasers( );
            return;
        }

        ApplyIdleMode(mode);
    }

    private void ApplyIdleMode(InkCanvasNextMode mode, bool cancelShapes = true)
    {
        // 切换工具即中断形状绘制（鼠标路径同样经过状态机，形状取消依赖此处）
        if (cancelShapes)
        {
            CancelShapes( );
        }

        if (IsReadOnly)
        {
            ConfigureSelectMode(false);
            return;
        }

        // 盖章期间保留已有选区
        if (Snapshot.IsStamp)
        {
            return;
        }

        ConfigureSelectMode(mode == InkCanvasNextMode.Select);
    }

    private void ConfigureSelectMode(bool inSelect)
    {
        if (inSelect)
        {
            selection.Invalidate( );
        }
        else
        {
            CancelSelectionGesture( );
            selection.Clear( );
        }
    }

    private void ApplyStrokes(StrokeCollection strokes, StrokeCollection? previous)
    {
        // 登记的平移属于上一份墨迹，换集合时丢弃，由新集合的越界检查接管
        pendingShift = default;

        // 命中测试器挂在旧集合上，手势先在旧集合上结束
        ResetTouchState( );
        Laser.Clear( );

        InkHost.Strokes.StrokesChanged -= OnStrokesChanged;
        InkHost.Strokes = strokes;
        InkHost.Strokes.StrokesChanged += OnStrokesChanged;

        selection.SyncCanvasStrokes(strokes);
        selection.Clear( );
        DrawingAttributes = DrawingAttributes with { Stamp = StampAction.None };

        ClearHistory( );
        EnsureStrokesFit( );
        UpdateEdgeHints( );
        StrokesReplaced?.Invoke(this, new StrokesReplacedEventArgs(strokes, previous ?? []));
    }

    /// <summary>
    /// 设置文档背景页面；页面为 null 或盒子无效时移除页面。与当前显示一致时不变。
    /// fitBox 为背景页在内容坐标中的 Uniform 适配盒子，决定 DocumentHost 的位置与尺寸，页面由布局居中等比适配；
    /// 页面与盒子成对提供，均取自同一页的背景引用
    /// </summary>
    public void SetDocumentPage(ImageSource? page, Rect? fitBox)
    {
        if (page is null || fitBox is not { Width: > 0, Height: > 0 })
        {
            if (DocumentHost.Child is null)
            {
                return;
            }

            DocumentHost.Child = null;
            DocumentHost.Visibility = Visibility.Collapsed;
            return;
        }

        var box = fitBox.Value;
        if (DocumentHost.Child is Image shown
            && ReferenceEquals(shown.Source, page)
            && DocumentHost.Width == box.Width
            && DocumentHost.Height == box.Height
            && DocumentHost.Margin.Left == box.X
            && DocumentHost.Margin.Top == box.Y)
        {
            return;
        }

        DocumentHost.Margin = new Thickness(box.X, box.Y, 0, 0);
        DocumentHost.Width = box.Width;
        DocumentHost.Height = box.Height;
        DocumentHost.Child = new Image { Source = page, Stretch = Stretch.Uniform };
        DocumentHost.Visibility = Visibility.Visible;

        FitBounds(box);
    }
}
