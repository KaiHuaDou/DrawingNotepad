using System.Collections.Generic;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace InkCanvasNext;

/// <summary>
/// 一条激光笔轨迹：按固定点数分段，段首沿用上段末点
/// </summary>
internal sealed class LaserStroke
{
    internal const int LaserChunkPoints = 16;

    /// <summary>
    /// 采样点去重距离的平方，0.5 内容 DIP
    /// </summary>
    internal const double LaserPointDistance2 = 0.25;

    private readonly VisualCanvas layer;
    private readonly DrawingAttributes attributes;
    private readonly SolidColorBrush brush;
    private readonly List<LaserChunk> chunks = [];

    private LaserChunk? chunk;
    private Point last;
    private bool hasLast;
    private Matrix transform = Matrix.Identity;

    internal LaserStroke(VisualCanvas layer, DrawingAttributes source)
    {
        this.layer = layer;

        attributes = source.Clone( );
        attributes.FitToCurve = false;
        attributes.IgnorePressure = true;
        attributes.IsHighlighter = false;
        attributes.StylusTip = StylusTip.Ellipse;
        attributes.StylusTipTransform = Matrix.Identity;

        brush = new SolidColorBrush(attributes.Color);
        brush.Freeze( );
    }

    /// <summary>
    /// 各段点数之和，含段间接续点
    /// </summary>
    internal int PointCount
    {
        get
        {
            var count = 0;
            foreach (var item in chunks)
            {
                count += item.Points.Count;
            }

            return count;
        }
    }

    internal int VisualCount => chunks.Count;

    internal bool IsEmpty => chunks.Count == 0;

    /// <summary>
    /// 最老一段的几何，供测试核对单点圆点
    /// </summary>
    internal System.Windows.Media.Geometry? HeadGeometry => chunks.Count > 0 ? chunks[0].Geometry : null;

    internal void Add(Point point, double time)
    {
        if (hasLast && Geometry.Distance2(last, point) <= LaserPointDistance2)
        {
            return;
        }

        if (chunk is null || chunk.Points.Count >= LaserChunkPoints)
        {
            var carry = chunk?.Points[^1];
            chunk = new LaserChunk(layer, transform);
            chunks.Add(chunk);

            if (carry is { } joint)
            {
                chunk.Add(joint);
            }
        }

        chunk.Add(new TimedPoint(point, time));
        chunk.Redraw(attributes, brush);
        last = point;
        hasLast = true;
    }

    internal void Expire(double cutoff)
    {
        while (chunks.Count > 0)
        {
            var head = chunks[0];
            var trimmed = head.Trim(cutoff);

            if (head.Points.Count == 0)
            {
                chunks.RemoveAt(0);
                head.RemoveVisual(layer);

                // 活动段整体过期后段指针悬空：续画必须新建可见段，首点也不参与去重
                if (ReferenceEquals(head, chunk))
                {
                    chunk = null;
                    hasLast = false;
                }

                continue;
            }

            if (trimmed)
            {
                head.Redraw(attributes, brush);
            }

            return;
        }
    }

    internal void Clear( )
    {
        foreach (var item in chunks)
        {
            item.RemoveVisual(layer);
        }

        chunks.Clear( );
        chunk = null;
        hasLast = false;
    }

    internal void Shift(Vector shift)
    {
        transform.OffsetX += shift.X;
        transform.OffsetY += shift.Y;

        foreach (var item in chunks)
        {
            item.SetTransform(transform);
        }
    }
}

/// <summary>
/// 轨迹中的一段：持有本段点集、视觉与可复用的临时 Stroke
/// </summary>
internal sealed class LaserChunk
{
    private readonly DrawingVisual visual;
    private Stroke? builder;

    internal LaserChunk(VisualCanvas layer, Matrix transform)
    {
        visual = new DrawingVisual( );
        if (!transform.IsIdentity)
        {
            visual.Transform = new MatrixTransform(transform);
        }

        layer.AddVisual(visual);
    }

    internal List<TimedPoint> Points { get; } = [];

    internal System.Windows.Media.Geometry? Geometry { get; private set; }

    internal void Add(TimedPoint point)
    {
        Points.Add(point);
    }

    /// <summary>
    /// 从头移除过期点，返回是否有删除
    /// </summary>
    internal bool Trim(double cutoff)
    {
        var count = 0;
        while (count < Points.Count && Points[count].Time < cutoff)
        {
            count++;
        }

        if (count == 0)
        {
            return false;
        }

        Points.RemoveRange(0, count);
        return true;
    }

    internal void Redraw(DrawingAttributes attributes, SolidColorBrush brush)
    {
        using var context = visual.RenderOpen( );

        if (Points.Count == 0)
        {
            Geometry = null;
            return;
        }

        var collection = new StylusPointCollection(Points.Count);
        foreach (var item in Points)
        {
            collection.Add(new StylusPoint(item.Position.X, item.Position.Y));
        }

        var stroke = builder;
        if (stroke is null)
        {
            stroke = new Stroke(collection, attributes);
            builder = stroke;
        }
        else
        {
            stroke.StylusPoints = collection;
        }

        Geometry = stroke.GetGeometry(attributes);
        if (Geometry is { } geometry)
        {
            context.DrawGeometry(brush, null, geometry);
        }
    }

    internal void RemoveVisual(VisualCanvas layer)
    {
        layer.RemoveVisual(visual);
    }

    internal void SetTransform(Matrix matrix)
    {
        visual.Transform = new MatrixTransform(matrix);
    }
}

/// <summary>
/// 带绘制时间的采样点
/// </summary>
internal readonly record struct TimedPoint(Point Position, double Time);
