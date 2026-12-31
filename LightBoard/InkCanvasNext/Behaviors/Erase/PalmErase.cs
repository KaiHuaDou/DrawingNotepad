using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace InkCanvasNext;

/// <summary>
/// 手掌面积通道：按下时按触点尺寸给 <see cref="TouchContact.Kind"/> 分类，
/// 手掌触点仍留在同一触点集合中，手势判定只读手指，擦除几何只读手掌。
/// 尺寸不可用的设备（0 或 1×1）不会产生手掌触点，全部路径退化为 4/5 指擦除
/// </summary>
public partial class InkCanvasNext
{
    private const double PalmLargeScreenWidth = 3000;
    private const double PalmLargeScreenRatio = 0.8;

    private double palmScreenWidthPx;

    /// <summary>
    /// 新触点的分类：单触点达标、靠近已有手掌触点、或与附近手指面积和超过阈值
    /// </summary>
    private bool ShouldTreatAsPalm(Point position, Size size)
    {
        if (Snapshot.IsReadOnly || !TouchContact.IsUsableSize(size))
        {
            return false;
        }

        if (options.IsPalmSize(size))
        {
            return true;
        }

        foreach (var contact in touches.Values)
        {
            if (!contact.IsPalm)
            {
                continue;
            }

            if (Geometry2D.Distance2(contact.Position, position) <= options.PalmClusterDistance2)
            {
                return true;
            }
        }

        return TryClusterToPalm(position, size);
    }

    /// <summary>
    /// 手掌被拆成多个小触点时按面积求和判定，命中后把候选触点改为手掌；
    /// 没有候选触点时不走面积通道，避免单个触点绕过长短边判据
    /// </summary>
    private bool TryClusterToPalm(Point position, Size size)
    {
        Span<int> ids = stackalloc int[touches.Count];
        var count = 0;
        var area = size.Width * size.Height;

        foreach (var (id, contact) in touches)
        {
            if (contact.IsPalm
                || !TouchContact.IsUsableSize(contact.Size)
                || Geometry2D.Distance2(contact.Position, position) > options.PalmClusterDistance2)
            {
                continue;
            }

            ids[count++] = id;
            area += contact.Size.Width * contact.Size.Height;
        }

        if (count == 0 || area <= options.PalmClusterMinArea)
        {
            return false;
        }

        for (var i = 0; i < count; i++)
        {
            MarkTouchAsPalm(ids[i]);
        }

        RefreshGestureAfterPalmMove( );
        return true;
    }

    /// <summary>
    /// 手指转为手掌：放弃其输出、移出位移跟踪；若它正驱动选区则交给剩余手指
    /// </summary>
    private void MarkTouchAsPalm(int id)
    {
        if (!touches.TryGetValue(id, out var contact) || contact.IsPalm)
        {
            return;
        }

        sessions.Owner(id)?.CancelPrimaryOutput(id);
        var palmContact = contact with { Kind = TouchKind.Palm };
        touches[id] = palmContact;
        touchStarts.Remove(id);
        sessions.Owner(id)?.UpdateContact(id, palmContact);

        if (SelectionDriverId == id)
        {
            SelectionDriverId = null;
            RebaseSelectionDriver( );
        }
    }

    /// <summary>
    /// 触点集合变化会换掉手势基线，迁出手掌触点后按当前会话重取
    /// </summary>
    private void RefreshGestureAfterPalmMove( )
    {
        foreach (var session in sessions.Snapshot( ))
        {
            if (session.Position.Kind == BehaviorKind.ViewTransform)
            {
                RebaseViewGesture(session);
            }
            else if (session.Position.Kind == BehaviorKind.SelectionTransform)
            {
                RefreshSelectionGesture( );
            }
        }
    }

    /// <summary>
    /// 手掌几何一次算全：生产路径与调试快照共用，避免公式分叉
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private PalmGeometry GetPalmGeometry(EraseState erase, OrderedDictionary<int, TouchContact> contacts)
    {
        erase.BuildPalmCluster(contacts, options.PalmClusterDistance2);
        if (erase.PalmCluster.Count == 0)
        {
            return default;
        }

        var (width, height) = PalmGeometry.Box(erase.PalmCluster);
        var diagonal = Math.Sqrt(width * width + height * height);
        var ratio = PalmGeometry.RatioFor(diagonal);
        if (PalmScreenWidth( ) > PalmLargeScreenWidth)
        {
            ratio *= PalmLargeScreenRatio;
        }

        var (center, radius) = contacts.GetEnvelopeCircle( );

        // 质心是仿射不变量：视口质心做一次坐标变换即可得到内容质心，
        // 不必逐触点调用 GetTouchPoint
        var canvasCenter = TranslatePoint(center, InkHost);
        var area = options.Eraser.PalmBaseDiameter * ratio;
        var envelope = radius * 2 + options.Eraser.PalmExtra;
        var max = MaxEraserDiameter;
        var raw = Math.Clamp(
            Math.Max(area, envelope),
            Math.Min(options.Eraser.PalmMinDiameter, max),
            max);

        return new(center, canvasCenter, width, height, diagonal, area, envelope, raw, contacts.GetContactSignature( ));
    }

    private double PalmScreenWidth( )
    {
        if (palmScreenWidthPx <= 0)
        {
            palmScreenWidthPx = SystemParameters.PrimaryScreenWidth * VisualTreeHelper.GetDpi(this).DpiScaleX;
        }

        return palmScreenWidthPx;
    }
}
