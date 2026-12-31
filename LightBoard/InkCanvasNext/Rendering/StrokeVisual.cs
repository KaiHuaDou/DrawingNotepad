using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace InkCanvasNext;

// 主操作笔画与选区覆盖共用的自绘层：在 UI 线程增量追加视觉
/// <summary>
/// 自绘图层容器：按添加顺序保存 Visual，不做布局与裁剪
/// 命中测试覆盖整个 RenderSize，作为 InkPresenter 的 Child 时提供空白区域的输入表面
/// </summary>
internal sealed class VisualCanvas : FrameworkElement
{
    private readonly List<Visual> visuals = [];

    internal int VisualCount => visuals.Count;

    internal void AddVisual(Visual visual)
    {
        visuals.Add(visual);
        AddVisualChild(visual);
    }

    internal void RemoveVisual(Visual visual)
    {
        visuals.Remove(visual);
        RemoveVisualChild(visual);
    }

    protected override Visual GetVisualChild(int index)
    {
        return visuals[index];
    }

    protected override int VisualChildrenCount => visuals.Count;

    protected override HitTestResult? HitTestCore(PointHitTestParameters hitTestParameters)
    {
        return new Rect(RenderSize).Contains(hitTestParameters.HitPoint)
            ? new PointHitTestResult(this, hitTestParameters.HitPoint)
            : null;
    }
}

internal sealed partial class StrokeVisual(DrawingAttributes drawingAttributes, StylusPoint initialPoint, TaperParameters? taper)
{
    private readonly DrawingAttributes drawingAttributes = drawingAttributes;

    // 湿墨段按原始采样点成形，整笔拟合留给收笔后的干墨
    private readonly DrawingAttributes segmentAttributes = drawingAttributes.CloneWithoutFit( );

    // 干墨按 Enabled 渐细；湿墨另受 Wet 开关控制，仅影响在途绘制，落笔后仍保留笔锋
    private readonly TaperParameters? dryTaper = taper;
    private readonly TaperParameters? wetTaper = taper is { Wet: true } ? taper : null;

    // 同一笔画的全部报文视觉共用一个容器，半透明与高亮笔按整笔叠加，段间重叠不叠色
    private readonly ContainerVisual visualRoot = new( )
    {
        Opacity = OpacityOf(drawingAttributes)
    };

    private readonly List<StylusPoint> incomingPoints = [];

    private DrawingVisual? tailVisual;
    private SolidColorBrush? brush;

    // 复用同一个临时 Stroke：每次只替换点集，避免新建 Stroke 时反复订阅
    // 共享的 DrawingAttributes 与点集事件，也避免临时笔画被属性事件列表长期持有
    private Stroke? segmentStroke;

    /// <summary>
    /// 已画进报文视觉的点数
    /// </summary>
    private int bodyDrawn;

    private int tailRenderedCount = -1;
    private bool attached;

    // 触点描述由设备决定，点集沿用首点描述才能继续收点
    internal Stroke Stroke { get; } = new Stroke(
        [with(initialPoint.Description), initialPoint],
        drawingAttributes
    );

    /// <summary>
    /// 湿墨视觉的承载层
    /// </summary>
    internal VisualCanvas? VisualCanvas { get; set; }

    internal void Add(StylusPoint point)
    {
        var points = Stroke.StylusPoints;
        if (points.Count > 0
            && Geometry2D.Distance2(points[^1], point) <= TouchSamples.SamePointDistance2)
        {
            return;
        }

        points.Add(point);
    }

    /// <summary>
    /// 按事件采样规则把本次触摸事件的采样点加入笔画，连续重复坐标只保留一个
    /// </summary>
    internal void AppendTouchPoints(TouchEventArgs e, UIElement canvas, bool upAtPreviousPosition = false)
    {
        incomingPoints.Clear( );
        TouchSamples.Append(incomingPoints, e, canvas, upAtPreviousPosition);
        foreach (var point in incomingPoints)
        {
            Add(point);
        }
    }

    internal void Redraw( )
    {
        if (VisualCanvas == null || Stroke.StylusPoints.Count == 0)
        {
            return;
        }

        if (!attached)
        {
            VisualCanvas.AddVisual(visualRoot);
            attached = true;
        }

        var count = Stroke.StylusPoints.Count;
        var tail = Taper.Tail(count, wetTaper);
        var bodyEnd = count - tail;

        if (bodyEnd > bodyDrawn)
        {
            var geometry = SegmentGeometry(Math.Max(0, bodyDrawn - 1), bodyEnd);
            bodyDrawn = bodyEnd;

            if (geometry is not null)
            {
                var visual = new DrawingVisual( );
                using (var context = visual.RenderOpen( ))
                {
                    context.DrawGeometry(brush ??= CreateBrush( ), null, geometry);
                }

                visualRoot.Children.Add(visual);
            }
        }

        RenderTail(bodyEnd, count, tail);
    }

    internal Stroke? BuildStroke( )
    {
        if (Stroke.StylusPoints.Count == 0)
        {
            return null;
        }

        Taper.Apply(Stroke, dryTaper);

        return Stroke;
    }

    internal void Cleanup( )
    {
        visualRoot.Children.Clear( );
        tailVisual = null;
        tailRenderedCount = -1;
        bodyDrawn = 0;

        if (attached && VisualCanvas is not null)
        {
            VisualCanvas.RemoveVisual(visualRoot);
        }

        attached = false;
    }

    private void RenderTail(int bodyEnd, int count, int tail)
    {
        if (tail <= 0)
        {
            if (tailVisual is not null)
            {
                visualRoot.Children.Remove(tailVisual);
                tailVisual = null;
            }

            tailRenderedCount = -1;
            return;
        }

        if (count == tailRenderedCount)
        {
            return;
        }

        if (tailVisual is null)
        {
            tailVisual = new DrawingVisual( );
            visualRoot.Children.Add(tailVisual);
        }

        tailRenderedCount = count;
        using var context = tailVisual.RenderOpen( );
        if (SegmentGeometry(Math.Max(0, bodyEnd - 1), count) is { } geometry)
        {
            context.DrawGeometry(brush ??= CreateBrush( ), null, geometry);
        }
    }

    private System.Windows.Media.Geometry? SegmentGeometry(int start, int end)
    {
        if (end <= start)
        {
            return null;
        }

        var points = Taper.CopyRange(Stroke.StylusPoints, start, end, wetTaper);
        if (segmentStroke is null)
        {
            segmentStroke = new Stroke(points, segmentAttributes);
        }
        else
        {
            segmentStroke.StylusPoints = points;
        }

        return segmentStroke.GetGeometry(segmentAttributes);
    }

    private SolidColorBrush CreateBrush( )
    {
        var color = drawingAttributes.Color;
        var brush = new SolidColorBrush(Color.FromRgb(color.R, color.G, color.B));
        brush.Freeze( );
        return brush;
    }

    private static double OpacityOf(DrawingAttributes attributes)
    {
        return attributes.IsHighlighter ? HighlighterOpacity : attributes.Color.A / 255.0;
    }
}
