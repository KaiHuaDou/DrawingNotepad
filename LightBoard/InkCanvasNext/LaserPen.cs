using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Media;

namespace InkCanvasNext;

/// <summary>
/// 激光笔轨迹控制器：持有全部轨迹、单调时钟与帧订阅
/// </summary>
internal sealed class LaserPen
{
    private const int LayerZIndex = 64;

    // 激光层整体半透明，段间共用的端点不会因两段各画一次而叠深
    private const double LaserOpacity = 0.75;

    private readonly VisualCanvas layer;
    private readonly List<LaserStroke> strokes = [];
    private readonly Stopwatch clock = Stopwatch.StartNew( );
    private LaserStroke? current;
    private Vector offset;

    internal LaserPen(Panel host, double lifetime)
    {
        Lifetime = lifetime;

        layer = new VisualCanvas { IsHitTestVisible = false, Opacity = LaserOpacity };
        Panel.SetZIndex(layer, LayerZIndex);
        host.Children.Add(layer);
    }

    /// <summary>
    /// 单调时钟，秒
    /// </summary>
    internal double Now => clock.Elapsed.TotalSeconds;

    internal double Lifetime { get; }

    internal bool IsActive => strokes.Count > 0;

    internal bool IsFrameHooked { get; private set; }

    /// <summary>
    /// 内容坐标累计平移量，供测试核对
    /// </summary>
    internal Vector ContentOffset => offset;

    internal int VisualCount
    {
        get
        {
            var count = 0;
            foreach (var stroke in strokes)
            {
                count += stroke.VisualCount;
            }

            return count;
        }
    }

    internal void Start(DrawingAttributes attributes, Point point)
    {
        if (current is not null)
        {
            End( );
        }

        var stroke = new LaserStroke(layer, attributes);
        strokes.Add(stroke);
        current = stroke;
        stroke.Add(point, Now);
        HookFrame( );
    }

    internal void Append(Point point)
    {
        current?.Add(point, Now);
    }

    internal void End( )
    {
        current = null;

        if (strokes.Count == 0)
        {
            UnhookFrame( );
        }
    }

    /// <summary>
    /// 放弃当前轨迹：第二指在起笔阈值内落下时调用
    /// </summary>
    internal void CancelCurrent( )
    {
        if (current is null)
        {
            return;
        }

        current.Clear( );
        strokes.Remove(current);
        current = null;

        if (strokes.Count == 0)
        {
            UnhookFrame( );
        }
    }

    internal void Clear( )
    {
        foreach (var stroke in strokes)
        {
            stroke.Clear( );
        }

        strokes.Clear( );
        current = null;
        UnhookFrame( );
    }

    /// <summary>
    /// 内容坐标整体平移时同步移动已画轨迹
    /// </summary>
    internal void Shift(Vector shift)
    {
        offset += shift;

        foreach (var stroke in strokes)
        {
            stroke.Shift(shift);
        }
    }

    /// <summary>
    /// 按时间从每条轨迹的头部移除过期点；帧回调与测试共用
    /// </summary>
    internal void Expire(double now)
    {
        var cutoff = now - Lifetime;

        for (var i = strokes.Count - 1; i >= 0; i--)
        {
            var stroke = strokes[i];
            stroke.Expire(cutoff);

            if (stroke.IsEmpty && !ReferenceEquals(stroke, current))
            {
                strokes.RemoveAt(i);
            }
        }

        if (strokes.Count == 0)
        {
            UnhookFrame( );
        }
    }

    private void HookFrame( )
    {
        if (IsFrameHooked)
        {
            return;
        }

        IsFrameHooked = true;
        CompositionTarget.Rendering += LaserFrame;
    }

    private void UnhookFrame( )
    {
        if (!IsFrameHooked)
        {
            return;
        }

        IsFrameHooked = false;
        CompositionTarget.Rendering -= LaserFrame;
    }

    private void LaserFrame(object? o, EventArgs e)
    {
        Expire(Now);
    }
}
