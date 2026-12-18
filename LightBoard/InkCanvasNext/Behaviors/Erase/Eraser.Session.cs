using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Windows;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private readonly VisualCanvas eraserLayer;
    private InputSession? primaryEraserOwner;

    internal Eraser Eraser { get; set; }

    internal bool EraserActive => IsAnyEraserActive( );

    internal bool EraserRecording => IsAnyEraserRecording( );

    /// <summary>
    /// 橡皮反馈圆上显示的文本；null 或空串时不显示
    /// </summary>
    public string? EraserLabel
    {
        get;
        set
        {
            field = value;
            Eraser.Label = value;

            foreach (var session in sessions.All)
            {
                if (session.Eraser is { } sessionEraser)
                {
                    sessionEraser.Label = value;
                }
            }
        }
    }

    private bool IsAnyEraserActive( )
    {
        foreach (var session in sessions.All)
        {
            if (session.Eraser is { Active: true })
            {
                return true;
            }
        }

        return false;
    }

    private bool IsAnyEraserRecording( )
    {
        foreach (var session in sessions.All)
        {
            if (session.Eraser is { Recording: true })
            {
                return true;
            }
        }

        return false;
    }

    private void UpdateEraserScale(double scale)
    {
        Eraser.Scale = scale;

        foreach (var session in sessions.All)
        {
            if (session.Eraser is { } sessionEraser)
            {
                sessionEraser.Scale = scale;
            }
        }
    }

    private void EnsureSessionEraser(InputSession session)
    {
        if (session.Eraser is not null)
        {
            return;
        }

        if (primaryEraserOwner is null)
        {
            Eraser.End( );
            Eraser.Scale = CurrentScale;
            Eraser.Label = EraserLabel;
            primaryEraserOwner = session;
            session.Eraser = Eraser;
            return;
        }

        session.Eraser = CreateSecondaryEraser( );
    }

    private Eraser CreateSecondaryEraser( )
    {
        return new Eraser(this, eraserLayer, options.Eraser)
        {
            Scale = CurrentScale,
            Label = EraserLabel
        };
    }

    private void ReleaseSessionEraser(InputSession session)
    {
        if (session.Eraser is not { } sessionEraser)
        {
            return;
        }

        sessionEraser.End( );

        if (ReferenceEquals(sessionEraser, Eraser))
        {
            primaryEraserOwner = null;
        }
        else
        {
            sessionEraser.Detach( );
        }

        session.Eraser = null;
    }

    private void EndEraserCycle(InputSession session)
    {
        var active = session.Eraser?.Active ?? false;

        SealEraseBatch( );
        session.Eraser?.End( );
        session.Erase?.EndAreaEraseCycle( );

        if (active)
        {
            RaiseOperationCompleted(InkCanvasOperation.Erase);
        }
    }

    private void UpdateAreaErasers( )
    {
        if (sessions.Count == 0)
        {
            return;
        }

        if (sessions.Count == 1)
        {
            UpdateAreaErasersCore(sessions.All[0]);
            return;
        }

        var snapshot = sessions.Snapshot( );
        foreach (var session in snapshot)
        {
            if (sessions.Contains(session))
            {
                UpdateAreaErasersCore(session);
            }
        }
    }

    private void UpdateAreaErasersCore(InputSession session)
    {
        if (UsesEraserCycle(session))
        {
            UpdateAreaEraser(session);
        }
        else if (session.Eraser is not null)
        {
            EndEraserCycle(session);
            ReleaseSessionEraser(session);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void UpdateAreaEraser(InputSession session)
    {
        if (!UsesEraserCycle(session))
        {
            EndEraserCycle(session);
            return;
        }

        EnsureSessionEraser(session);
        if (session.Eraser is not { } sessionEraser)
        {
            return;
        }

        var contacts = session.Contacts;

        if (session.Position.IsPalmErase && session.Erase is { } erase)
        {
            var (fingerCount, palmCount) = CountTouches(contacts);

            if (palmCount > 0)
            {
                var geometry = GetPalmGeometry(erase, contacts);
                var restart = !erase.AreaEraseCycle || geometry.ClusterSignature != erase.AreaClusterSignature;

                // 手掌簇组成变化（新掌落下、种子掌抬起、碎片合并）意味着擦除主体换了：
                // 命中测试器不能沿旧中心到新中心的线段扫过，必须在新中心原地重建；
                // 同时重开调整窗口，让新主体重新决定直径
                if (restart)
                {
                    erase.BeginAreaEraseCycle( );
                    erase.AreaClusterSignature = geometry.ClusterSignature;
                }

                sessionEraser.Diameter = ResolvePalmDiameter(erase, geometry);
                sessionEraser.Show(geometry.Center);

                if (restart && sessionEraser.Active)
                {
                    sessionEraser.Rebase(geometry.CanvasCenter);
                }

                sessionEraser.Update(geometry.CanvasCenter);
                return;
            }

            // 面积周期里手掌抬走后剩余手指停止擦除；手指也空时同样结束，避免空集合落到原点
            if (erase.AreaEraseUsed || fingerCount == 0)
            {
                EndEraserCycle(session);
                return;
            }

            var (screenCenter, radius) = GetEnvelopeCircle(contacts, options.PalmEraseFingers);
            sessionEraser.Diameter = radius * 2 + options.Eraser.PalmExtra;
            sessionEraser.Show(screenCenter);
            sessionEraser.Update(GetCanvasCenter(contacts, options.PalmEraseFingers, InnerCanvas));
        }
        else
        {
            if (!TryGetFirstFinger(contacts, out var contact))
            {
                EndEraserCycle(session);
                return;
            }

            sessionEraser.Diameter = EraserDiameter;
            sessionEraser.Show(contact.Position);
            sessionEraser.Update(contact.Device.GetTouchPoint(InnerCanvas).Position);
        }
    }
}
