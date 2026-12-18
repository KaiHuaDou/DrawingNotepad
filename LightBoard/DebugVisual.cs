using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

using InkCanvasNext;

namespace LightBoard;

// 调试模式浮层：左上总览与逐会话状态，标题下方工具快照与笔触，右上画布信息，右中计数，右下运行时指标，
// 底部参数面板提供 1:1 半径圆与距离线，边缘自动滚动热区以红色虚线标出，活动触点按所属会话着色绘制
internal sealed partial class DebugVisual : FrameworkElement
{
    private const double PanelWidth = 900;
    private const double PanelHeight = 350;
    private const double PanelBottomMargin = 70;

    private const double SideMargin = 40;
    private const double CountRowHeight = 34;
    private const double CountColumnGap = 110;

    private const double StatusSampleIntervalMs = 100;
    private const double TouchSampleIntervalMs = 1000.0 / 60.0;
    private const double CenterColumnTop = 104;
    private const double CenterColumnGap = 48;

    // 状态侧栏：单列、无背景，只靠标题下的细线分组，避免大面积遮挡画布
    private const double StatusFontSize = 13;
    private const double StatusGroupGap = 8;
    private const double StatusLabelGap = 10;
    private const double StatusRowHeight = 18;
    private const double StatusTitleHeight = 22;
    private const string Dash = "—";

    private static readonly Typeface Font = new("Segoe UI");

    private static readonly Brush TextBrush = MakeBrush("#FFE6E6E6");
    private static readonly Brush DimBrush = MakeBrush("#FF9AA0AC");

    private static readonly Brush[] Palette =
    [
        MakeBrush("#FF4CC2FF"),
        MakeBrush("#FF2BD9C7"),
        MakeBrush("#FFECD201"),
        MakeBrush("#FFFF9F43"),
        MakeBrush("#FFF25767"),
        MakeBrush("#FFA0AAB8"),
    ];

    private static readonly Pen ThinPen = MakePen(MakeBrush("#66FFFFFF"), 1);
    private static readonly Pen DashPen = MakePen(MakeBrush("#CCFFFFFF"), 2, new DashStyle([4, 3], 0));
    private static readonly Pen EdgeScrollPen = MakePen(MakeBrush("#E0FF3B30"), 1.5, new DashStyle([6, 4], 0));

    // 与 Palette 等长：距离行与触点标记直接按下标取色
    private static readonly Pen[] RowPens = [.. Palette.Select(color => MakePen(color, 2))];
    private static readonly Pen[] PalmTouchPens = [.. Palette.Select(color => MakePen(color, 1.5, new DashStyle([5, 3], 0)))];
    private static readonly Pen UnownedTouchPen = MakePen(DimBrush, 1.5, new DashStyle([3, 3], 0));

    // 留 0.5 ms 余量，避免 60 Hz 屏幕因帧间隔抖动跳过整帧
    private static readonly long TouchSampleIntervalTicks = (long) (Stopwatch.Frequency * (TouchSampleIntervalMs - 0.5) / 1000.0);

    private readonly InkCanvasNext.InkCanvasNext canvas;
    private readonly DispatcherTimer countTimer;
    private readonly FrameRateMeter frameMeter = new( );
    private double lastScale;
    private DebugSnapshot lastStatus;
    private DrawingGroup? contentDrawing;
    private DebugTouchSnapshot[] lastTouches = [];
    private long lastTouchSampleTimestamp;
    private (double Rate, double Longest) lastFrames = (-1, -1);

    internal DebugVisual(InkCanvasNext.InkCanvasNext canvas)
    {
        this.canvas = canvas;
        lastScale = canvas.CurrentScale;
        lastStatus = canvas.CaptureDebugSnapshot( );
        lastTouchSampleTimestamp = Stopwatch.GetTimestamp( );

        canvas.ViewOrSelectionChanged += (_, _) =>
        {
            if (Math.Abs(canvas.CurrentScale - lastScale) > 1e-9)
            {
                lastScale = canvas.CurrentScale;
                RenderContent( );
            }
        };

        // 文本与运行时指标按固定节拍采样；仅在数值变化时重绘
        countTimer = new DispatcherTimer(
            TimeSpan.FromMilliseconds(StatusSampleIntervalMs),
            DispatcherPriority.Normal,
            (_, _) => Refresh( ),
            Dispatcher.CurrentDispatcher
        );

        // 视口尺寸变化时热区线与面板位置变化，重新生成内容绘制
        SizeChanged += (_, _) => RenderContent( );

        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
            {
                frameMeter.Start( );
                Refresh(force: true);
                SyncTouchMarkers(force: true);
                lastTouchSampleTimestamp = Stopwatch.GetTimestamp( );
                countTimer.Start( );
                CompositionTarget.Rendering -= OnCompositionFrame;
                CompositionTarget.Rendering += OnCompositionFrame;
            }
            else
            {
                countTimer.Stop( );
                frameMeter.Stop( );
                CompositionTarget.Rendering -= OnCompositionFrame;
            }
        };
    }

    protected override void OnRender(DrawingContext dc)
    {
        var dip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        DrawTouchMarkers(dc, lastTouches, dip);

        if (contentDrawing is not null)
        {
            dc.DrawDrawing(contentDrawing);
        }
    }

    private void RenderContent( )
    {
        var dip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var status = lastStatus;
        var drawing = new DrawingGroup( );
        using (var dc = drawing.Open( ))
        {
            DrawEdgeScrollZones(dc);

            var leftGroups = BuildStatus(status);
            var leftLayout = MeasureColumn(leftGroups, dip);
            var leftWidth = ColumnWidth(leftLayout);
            DrawColumn(dc, leftGroups, SideMargin, SideMargin, leftLayout, dip);

            var right = RenderSize.Width - SideMargin;
            var canvasGroups = BuildCanvasInfo(status);
            var canvasLayout = MeasureColumn(canvasGroups, dip);
            var canvasBottom = DrawColumnRight(dc, canvasGroups, right, SideMargin, canvasLayout, dip);

            var runtimeGroups = BuildRuntime(lastRuntime);
            var runtimeLayout = MeasureColumn(runtimeGroups, dip);
            var runtimeHeight = ColumnHeight(runtimeGroups);
            var runtimeTop = Math.Max(SideMargin, RenderSize.Height - SideMargin - runtimeHeight);
            DrawColumnRight(dc, runtimeGroups, right, runtimeTop, runtimeLayout, dip);

            DrawCounts(dc, dip, canvasBottom, runtimeTop);

            // 工具与笔触放在标题下方居中，夹在左右两栏之间
            var toolGroups = BuildTool(status.Tool);
            var penGroups = BuildPen(status.Pen);
            var toolLayout = MeasureColumn(toolGroups, dip);
            var penLayout = MeasureColumn(penGroups, dip);
            var toolWidth = ColumnWidth(toolLayout);
            var penWidth = ColumnWidth(penLayout);
            var centerWidth = toolWidth + CenterColumnGap + penWidth;
            var rightWidth = Math.Max(ColumnWidth(canvasLayout), ColumnWidth(runtimeLayout));
            var centerMin = SideMargin + leftWidth + 24;
            var centerMax = Math.Max(centerMin, right - rightWidth - 24 - centerWidth);
            var centerLeft = Math.Clamp((RenderSize.Width - centerWidth) / 2, centerMin, centerMax);
            DrawColumn(dc, toolGroups, centerLeft, CenterColumnTop, toolLayout, dip);
            DrawColumn(dc, penGroups, centerLeft + toolWidth + CenterColumnGap, CenterColumnTop, penLayout, dip);

            var panelLeft = Math.Max(0, (RenderSize.Width - PanelWidth) / 2);
            var panelTop = Math.Max(0, RenderSize.Height - PanelHeight - PanelBottomMargin);
            dc.PushTransform(new TranslateTransform(panelLeft, panelTop));
            DrawRadii(dc, dip);
            DrawDistances(dc, dip);
            dc.Pop( );
        }

        contentDrawing = drawing;
        InvalidateVisual( );
    }

    private void Refresh(bool force = false)
    {
        frameMeter.Sample(StatusSampleIntervalMs);
        var frames = (frameMeter.Rate, frameMeter.LongestFrame);
        var runtime = SampleRuntime( );
        var status = canvas.CaptureDebugSnapshot( );
        if (!force && status.SameAs(lastStatus) && frames == lastFrames && runtime == lastRuntime)
        {
            return;
        }

        lastStatus = status;
        lastFrames = frames;
        lastRuntime = runtime;
        RenderContent( );
    }

    // 触点按 60 Hz 节拍同步，其余内容由 10 Hz 定时器刷新
    private void OnCompositionFrame(object? o, EventArgs e)
    {
        var now = Stopwatch.GetTimestamp( );
        var elapsed = now - lastTouchSampleTimestamp;
        if (elapsed < TouchSampleIntervalTicks)
        {
            return;
        }

        // 保留超出节拍的时间，高刷新率屏幕上不会因整帧丢弃而降到更低频率；最多保留一个节拍避免卡顿后追帧
        var excess = Math.Min(elapsed - TouchSampleIntervalTicks, TouchSampleIntervalTicks);
        lastTouchSampleTimestamp = now - excess;
        SyncTouchMarkers(force: false);
    }

    private void SyncTouchMarkers(bool force)
    {
        if (canvas.ActiveTouchCount == 0)
        {
            if (force || lastTouches.Length > 0)
            {
                lastTouches = [];
                InvalidateVisual( );
            }

            return;
        }

        var touches = canvas.CaptureDebugTouches( );
        if (!force && TouchMarkersEqual(touches, lastTouches))
        {
            return;
        }

        lastTouches = touches;
        InvalidateVisual( );
    }

    private static bool TouchMarkersEqual(DebugTouchSnapshot[] left, DebugTouchSnapshot[] right)
    {
        if (left.Length != right.Length)
        {
            return false;
        }

        for (var i = 0; i < left.Length; i++)
        {
            if (left[i] != right[i])
            {
                return false;
            }
        }

        return true;
    }

    // 活动触点按所属会话着色：手指用实线、手掌用虚线，轮廓取设备上报的触点面积
    private static void DrawTouchMarkers(DrawingContext dc, DebugTouchSnapshot[] touches, double dip)
    {
        foreach (var touch in touches)
        {
            var slot = touch.Owner >= 0 ? touch.Owner % Palette.Length : -1;
            var brush = slot >= 0 ? Palette[slot] : DimBrush;
            var pen = touch.Kind == TouchKind.Palm
                ? (slot >= 0 ? PalmTouchPens[slot] : UnownedTouchPen)
                : (slot >= 0 ? RowPens[slot] : UnownedTouchPen);
            var radiusX = Math.Max(8, touch.Size.Width / 2);
            var radiusY = Math.Max(8, touch.Size.Height / 2);

            dc.DrawEllipse(null, pen, touch.Position, radiusX, radiusY);
            dc.DrawEllipse(brush, null, touch.Position, 2.5, 2.5);

            var kind = touch.Kind == TouchKind.Palm ? "Palm" : touch.Synthetic ? "Synthetic" : "Finger";
            var owner = slot >= 0 ? $"S{slot}" : "无会话";
            Text(dc, $"#{touch.Id} {owner} {kind}", 12, TextBrush, touch.Position.X + 12, touch.Position.Y - 22, dip);
        }
    }

    private static SolidColorBrush MakeBrush(string hex)
    {
        var brush = new SolidColorBrush((Color) ColorConverter.ConvertFromString(hex));
        brush.Freeze( );
        return brush;
    }

    private static Pen MakePen(Brush brush, double thickness, DashStyle? dash = null)
    {
        var pen = new Pen(brush, thickness) { DashStyle = dash };
        pen.Freeze( );
        return pen;
    }
}
