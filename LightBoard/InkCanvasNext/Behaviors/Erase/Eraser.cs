using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Shapes;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private readonly Eraser eraser;

    private InputSession? primaryEraserOwner;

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
            eraser.Label = value;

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
        eraser.Scale = scale;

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
            eraser.End( );
            eraser.Scale = CurrentScale;
            eraser.Label = EraserLabel;
            primaryEraserOwner = session;
            session.Eraser = eraser;
            return;
        }

        session.Eraser = CreateSecondaryEraser( );
    }

    private Eraser CreateSecondaryEraser( )
    {
        var feedback = new Grid { Style = (Style)FindResource("EraserFeedbackStyle") };
        feedback.Children.Add(new Ellipse { Style = (Style)FindResource("EraserFeedbackEllipseStyle") });

        var label = new TextBlock { Style = (Style)FindResource("EraserFeedbackLabelStyle") };
        feedback.Children.Add(label);
        EraserOverlayCanvas.Children.Add(feedback);

        return new Eraser(this, feedback, label, options.Eraser)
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

        if (ReferenceEquals(sessionEraser, eraser))
        {
            primaryEraserOwner = null;
        }
        else
        {
            EraserOverlayCanvas.Children.Remove(sessionEraser.FeedbackElement);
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

internal sealed class Eraser(InkCanvasNext owner, FrameworkElement feedback, TextBlock label, EraserParameters parameters)
{
    private readonly double rebuildThreshold = parameters.RebuildThreshold;

    private IncrementalStrokeHitTester? hitTester;

    private double hitTesterDiameter;

    internal FrameworkElement FeedbackElement => feedback;

    internal double Diameter { get; set; } = parameters.Diameter;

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
            label.Text = value;
            label.Visibility = Active && !string.IsNullOrEmpty(value) ? Visibility.Visible : Visibility.Collapsed;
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

    private double LogicalDiameter { get => Math.Max(Diameter / Scale, field); } = parameters.MinLogicalDiameter;

    internal void Show(Point screenPosition)
    {
        feedback.Width = Diameter;
        feedback.Height = Diameter;
        Canvas.SetLeft(feedback, screenPosition.X - Diameter / 2);
        Canvas.SetTop(feedback, screenPosition.Y - Diameter / 2);
        feedback.Visibility = Visibility.Visible;
        label.Visibility = string.IsNullOrEmpty(Label) ? Visibility.Collapsed : Visibility.Visible;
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
        try
        {
            DropHitTester( );
            CreateHitTester(canvasPosition);
        }
        finally
        {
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
        feedback.Visibility = Visibility.Collapsed;
        label.Visibility = Visibility.Collapsed;

        if (!Active)
        {
            return;
        }

        Active = false;
        DropHitTester( );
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
}
