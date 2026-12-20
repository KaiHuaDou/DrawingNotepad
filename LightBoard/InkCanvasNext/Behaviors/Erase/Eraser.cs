using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;

namespace InkCanvasNext;

internal sealed class Eraser(InkCanvasNext owner, VisualCanvas host, EraserParameters parameters)
{
    private const double LabelFontSize = 22;

    private static readonly SolidColorBrush FillBrush = CreateBrush(0xAA, 0xFE, 0xFE, 0xFE);
    private static readonly SolidColorBrush BorderBrush = CreateBrush(0xAA, 0x33, 0x33, 0x33);
    private static readonly Pen BorderPen = CreatePen(BorderBrush, 2);
    private static readonly SolidColorBrush LabelBrush = CreateBrush(0xFF, 0x1E, 0x1E, 0x1E);
    private static readonly Typeface LabelTypeface = new(SystemFonts.MessageFontFamily, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

    private readonly DrawingVisual visual = new( );
    private readonly double rebuildThreshold = parameters.RebuildThreshold;

    private IncrementalStrokeHitTester? hitTester;
    private double hitTesterDiameter;
    private FormattedText? labelLayout;
    private string? labelLayoutText;
    private double labelLayoutDpi;
    private bool attached;
    private Point center;
    private double renderedDiameter = double.NaN;

    internal double Diameter { get; set; } = parameters.Diameter;

    internal InputSession? Session { get; set; }

    /// <summary>
    /// 反馈圆上显示的文本；null 或空串时只显示圆
    /// </summary>
    internal string? Label
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            if (FeedbackVisible)
            {
                Render( );
            }
        }
    }

    /// <summary>
    /// 画布缩放，由 CurrentScale 写入，用于视口直径与内容直径换算
    /// </summary>
    internal double Scale { get; set; } = 1.0;

    /// <summary>
    /// 擦除周期是否开着：从本周期第一次推进命中测试到周期结束
    /// </summary>
    internal bool Active { get; private set; }

    /// <summary>
    /// 命中测试进行中：这段窗口里的画布增删都由擦除器产生
    /// </summary>
    internal bool Recording { get; private set; }

    internal bool FeedbackVisible { get; private set; }

    internal Point FeedbackCenter => center;

    internal bool FeedbackLabelVisible => FeedbackVisible && !string.IsNullOrEmpty(Label);

    private double LogicalDiameter { get => Math.Max(Diameter / Scale, field); } = parameters.MinLogicalDiameter;

    internal void Show(Point screenPosition)
    {
        if (FeedbackVisible && center == screenPosition && renderedDiameter == Diameter)
        {
            return;
        }

        FeedbackVisible = true;
        center = screenPosition;
        Render( );
    }

    private void Start(Point canvasPosition)
    {
        if (Active)
        {
            return;
        }

        Active = true;
        CreateHitTester(canvasPosition);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void Move(Point canvasPosition)
    {
        if (!Active)
        {
            return;
        }

        hitTester?.AddPoint(canvasPosition);
    }

    internal void Update(Point canvasPosition)
    {
        // 命中回调里的画布增删属于当前批次，窗口要盖住整段命中测试
        Recording = true;
        owner.BeginEraseRecording(Session);
        try
        {
            if (!Active)
            {
                Start(canvasPosition);
            }
            else
            {
                SyncHitTester(canvasPosition);
                Move(canvasPosition);
            }
        }
        finally
        {
            owner.EndEraseRecording( );
            Recording = false;
        }
    }

    /// <summary>
    /// 擦除主体切换时在新位置原地重建命中测试器：
    /// AddPoint 会沿上一采样点到新点的线段扫过，中心跳变必须断开这条路径
    /// </summary>
    internal void Rebase(Point canvasPosition)
    {
        if (!Active)
        {
            return;
        }

        // 结算旧测试器时可能补发命中，画布增删仍属于当前擦除批次
        Recording = true;
        owner.BeginEraseRecording(Session);
        try
        {
            DropHitTester( );
            CreateHitTester(canvasPosition);
        }
        finally
        {
            owner.EndEraseRecording( );
            Recording = false;
        }
    }

    private void SyncHitTester(Point canvasPosition)
    {
        if (hitTester is null)
        {
            return;
        }

        if (Math.Abs(LogicalDiameter - hitTesterDiameter) < rebuildThreshold)
        {
            return;
        }

        DropHitTester( );
        CreateHitTester(canvasPosition);
    }

    private void DropHitTester( )
    {
        if (hitTester is null)
        {
            return;
        }

        hitTester.StrokeHit -= OnStrokeHit;
        hitTester.EndHitTesting( );
        hitTester = null;
    }

    internal void End( )
    {
        // 未开擦除周期时也会调用：隐藏先于 Active 判定，否则橡皮圈残留到下一次擦除
        Hide( );

        if (!Active)
        {
            return;
        }

        Active = false;
        DropHitTester( );
    }

    internal void Detach( )
    {
        Hide( );

        if (!attached)
        {
            return;
        }

        host.RemoveVisual(visual);
        attached = false;
    }

    private void Hide( )
    {
        if (!FeedbackVisible)
        {
            return;
        }

        FeedbackVisible = false;
        using var dc = visual.RenderOpen( );
    }

    private void Render( )
    {
        if (!attached)
        {
            host.AddVisual(visual);
            attached = true;
        }

        using var dc = visual.RenderOpen( );
        var radius = Diameter / 2;
        dc.DrawEllipse(FillBrush, BorderPen, center, radius, radius);
        renderedDiameter = Diameter;

        if (FormatLabel( ) is { } text)
        {
            dc.DrawText(text, new Point(center.X - text.Width / 2, center.Y - text.Height / 2));
        }
    }

    private FormattedText? FormatLabel( )
    {
        var text = Label;
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        var dpi = VisualTreeHelper.GetDpi(host).PixelsPerDip;
        if (labelLayout is not null && labelLayoutText == text && labelLayoutDpi == dpi)
        {
            return labelLayout;
        }

        labelLayout = new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            LabelTypeface,
            LabelFontSize,
            LabelBrush,
            dpi);
        labelLayoutText = text;
        labelLayoutDpi = dpi;
        return labelLayout;
    }

    private void CreateHitTester(Point position)
    {
        var diameter = LogicalDiameter;
        var shape = new EllipseStylusShape(diameter, diameter);
        hitTester = owner.InnerCanvas.Strokes.GetIncrementalStrokeHitTester(shape);
        hitTester.StrokeHit += OnStrokeHit;
        hitTesterDiameter = diameter;
        hitTester.AddPoint(position);
    }

    private void OnStrokeHit(object sender, StrokeHitEventArgs e)
    {
        var hitStroke = e.HitStroke;

        if (!owner.InnerCanvas.Strokes.Contains(hitStroke))
        {
            return;
        }

        owner.ReplaceErasedStroke(hitStroke, e.GetPointEraseResults( ));
    }

    private static SolidColorBrush CreateBrush(byte alpha, byte red, byte green, byte blue)
    {
        var brush = new SolidColorBrush(Color.FromArgb(alpha, red, green, blue));
        brush.Freeze( );
        return brush;
    }

    private static Pen CreatePen(Brush brush, double thickness)
    {
        var pen = new Pen(brush, thickness);
        pen.Freeze( );
        return pen;
    }
}
