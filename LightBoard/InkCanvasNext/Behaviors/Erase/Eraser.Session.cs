using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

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
            Eraser.Session = session;
            primaryEraserOwner = session;
            session.Eraser = Eraser;
            return;
        }

        session.Eraser = CreateSecondaryEraser(session);
    }

    private Eraser CreateSecondaryEraser(InputSession session)
    {
        return new Eraser(this, eraserLayer, options.Eraser)
        {
            Scale = CurrentScale,
            Label = EraserLabel,
            Session = session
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
            Eraser.Session = null;
        }
        else
        {
            sessionEraser.Session = null;
            sessionEraser.Detach( );
        }

        session.Eraser = null;
    }

    private void EndEraserCycle(InputSession session)
    {
        var active = session.Eraser?.Active ?? false;

        SealEraseBatch(session);
        session.Eraser?.End( );
        session.Erase?.EndAreaEraseCycle( );

        if (active)
        {
            RaiseOperationCompleted(InkCanvasOperation.Erase);
        }
    }

    private void UpdateErasers(TouchEventArgs? e = null)
    {
        if (sessions.Count == 0)
        {
            HideLineEraserCursor( );
            return;
        }

        if (sessions.Count == 1)
        {
            UpdateErasersCore(sessions.All[0], e);
            return;
        }

        var snapshot = sessions.Snapshot( );
        foreach (var session in snapshot)
        {
            if (sessions.Contains(session))
            {
                UpdateErasersCore(session, e);
            }
        }
    }

    private void UpdateErasersCore(InputSession session, TouchEventArgs? e)
    {
        var toolMatches = !session.Position.IsToolErase || session.Erase is not { ToolMismatch: true };
        if (toolMatches && UsesStrokeErase(session))
        {
            if (session.Eraser is not null)
            {
                EndEraserCycle(session);
                ReleaseSessionEraser(session);
            }

            UpdateStrokeEraser(session, e);
            UpdateStrokeEraserCursor(session);
            return;
        }

        ReleaseStrokeEraser(session);

        if (toolMatches && Snapshot.UsesEraserCycle(session))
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
        if (!Snapshot.UsesEraserCycle(session))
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
        var (fingerCount, palmCount) = contacts.CountTouches( );
        var erase = session.Erase;

        if (palmCount > 0 && erase is not null)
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

            sessionEraser.Diameter = erase.ResolvePalmDiameter(geometry, options.Eraser.PalmSizeAdjustDuration);
            sessionEraser.Show(geometry.Center);

            if (restart && sessionEraser.Active)
            {
                sessionEraser.Rebase(geometry.CanvasCenter);
            }

            sessionEraser.Update(geometry.CanvasCenter);
            return;
        }

        // 面积周期里手掌抬走后剩余手指停止擦除；手指也空时同样结束，避免空集合落到原点
        if (erase is { AreaEraseUsed: true } || fingerCount == 0)
        {
            EndEraserCycle(session);
            return;
        }

        var (screenCenter, radius) = contacts.GetEnvelopeCircle( );
        var diameter = fingerCount == 1
            ? EraserDiameter
            : Math.Clamp(
                Math.Max(EraserDiameter, radius * 2 + options.Eraser.PalmExtra),
                EraserParameters.DiameterMin,
                EraserParameters.DiameterMax);
        var canvasCenter = contacts.GetCanvasCenter(InnerCanvas);

        sessionEraser.Diameter = diameter;
        sessionEraser.Show(screenCenter);

        if (erase is not null)
        {
            var signature = contacts.GetContactSignature( );
            if (signature != erase.FingerClusterSignature)
            {
                erase.FingerClusterSignature = signature;
                if (sessionEraser.Active)
                {
                    sessionEraser.Rebase(canvasCenter);
                }
            }
        }

        sessionEraser.Update(canvasCenter);
    }
}
