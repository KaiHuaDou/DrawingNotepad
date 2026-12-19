using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private readonly VisualCanvas multiTouchCanvas = new( );

    internal int MultiTouchVisualCount => multiTouchCanvas.VisualCount;

    private void StartPrimaryStroke(InputSession session, int touchId, Point canvasPoint)
    {
        if (!Snapshot.AllowsMultiDraw || Snapshot.IsShape || Snapshot.IsStamp || Snapshot.IsLaser)
        {
            return;
        }

        if (!session.TryGetPointer(touchId, out var pointer))
        {
            return;
        }

        var attributes = InnerCanvas.DefaultDrawingAttributes.Clone( );
        var initialPoint = new StylusPoint(canvasPoint.X, canvasPoint.Y, DefaultPressure);
        var strokeVisual = new StrokeVisual(attributes, initialPoint, Taper.Effective(options.Taper, attributes))
        {
            VisualCanvas = multiTouchCanvas
        };

        pointer.Primary = new PrimaryPointer { Stroke = strokeVisual };
        strokeVisual.Redraw( );
    }

    /// <summary>
    /// 主操作进入自绘输出时为该会话的全部在屏手指启动各自输出
    /// </summary>
    private void StartPrimaryOutputs(InputSession session)
    {
        if (Snapshot.IsShape || Snapshot.IsStamp)
        {
            return;
        }

        if (Snapshot.IsLaser)
        {
            foreach (var (id, contact) in session.Contacts)
            {
                if (contact.IsPalm || Laser.HasCurrent(id))
                {
                    continue;
                }

                Laser.Start(id, InnerCanvas.DefaultDrawingAttributes, contact.Device.GetTouchPoint(InnerCanvas).Position);
            }

            return;
        }

        if (!Snapshot.AllowsMultiDraw)
        {
            return;
        }

        foreach (var (id, contact) in session.Contacts)
        {
            if (contact.IsPalm)
            {
                continue;
            }

            if (session.TryGetPointer(id, out var pointer) && pointer.Primary?.Stroke is not null)
            {
                continue;
            }

            StartPrimaryStroke(session, id, contact.Device.GetTouchPoint(InnerCanvas).Position);
        }
    }

    /// <summary>
    /// 统一进入自绘主操作输出：保住原生在绘笔画、切换编辑模式并启动会话内全部手指的自绘输出
    /// </summary>
    private void EnterCustomPrimaryPipeline(InputSession session, PrimaryState primary, SessionPosition? from)
    {
        HandOffDrawingStroke(from, continues: true);
        ReleaseAll(session);
        InnerCanvas.EditingMode = InkCanvasEditingMode.None;
        InnerCanvas.ClearWet( );
        CaptureAll(session);
        StartPrimaryOutputs(session);
        primary.CustomPipeline = true;

        if (Snapshot.IsStamp)
        {
            primary.StampArmed = false;
        }
    }

    /// <summary>
    /// 迁入多指输出或掌擦前保住原生在绘笔画
    /// InkCanvas 切换编辑模式丢弃在绘笔画；continues 为 true 时收笔处不渐细，末端由多指笔画续接
    /// </summary>
    private void HandOffDrawingStroke(SessionPosition? from, bool continues = false)
    {
        if (from is { } position && (position.Kind == BehaviorKind.Primary || position.IsToolErase))
        {
            InnerCanvas.CommitStroke(continues);
        }
    }

    /// <summary>
    /// 放弃某个指针的主操作输出（指针转手掌等场景），保留会话成员关系
    /// </summary>
    private static void CancelPrimaryOutput(InputSession session, int touchId)
    {
        if (!session.TryGetPointer(touchId, out var pointer))
        {
            return;
        }

        if (pointer.Primary?.Stroke is { } strokeVisual)
        {
            strokeVisual.Cleanup( );
        }

        pointer.Primary = null;
    }

    private void CancelMultiTouchStroke(int touchId)
    {
        if (sessions.Owner(touchId) is { } session)
        {
            CancelPrimaryOutput(session, touchId);
        }
    }

    private bool ContinueMultiTouchStroke(InputSession session, TouchEventArgs e)
    {
        if (!session.TryGetPointer(e.TouchDevice.Id, out var pointer)
            || pointer.Primary?.Stroke is not { } strokeVisual)
        {
            return false;
        }

        AppendTouchPoints(strokeVisual, e);
        strokeVisual.Redraw( );
        return true;
    }

    /// <summary>
    /// 把本次触摸报文里的全部采样点加入笔画；中间点集合为空时取当前点
    /// </summary>
    private void AppendTouchPoints(StrokeVisual strokeVisual, TouchEventArgs e)
    {
        var points = e.GetIntermediateTouchPoints(InnerCanvas);

        foreach (var point in points)
        {
            strokeVisual.Add(ToStylusPoint(point.Position));
        }

        var current = e.GetTouchPoint(InnerCanvas).Position;
        if (points.Count == 0 || points[points.Count - 1].Position != current)
        {
            strokeVisual.Add(ToStylusPoint(current));
        }
    }

    private static StylusPoint ToStylusPoint(Point point)
    {
        return new StylusPoint(point.X, point.Y, DefaultPressure);
    }

    private bool EndPrimaryPointer(InputSession session, int touchId)
    {
        if (!session.TryGetPointer(touchId, out var pointer))
        {
            return false;
        }

        if (pointer.Primary?.Stroke is not { } strokeVisual)
        {
            return false;
        }

        var stroke = strokeVisual.BuildStroke( );
        if (stroke is not null)
        {
            InnerCanvas.Strokes.Add(stroke);
        }

        strokeVisual.Cleanup( );
        pointer.Primary = null;

        return true;
    }

    private void EndMultiTouch(InputSession session)
    {
        foreach (var id in session.Pointers.Keys.ToArray( ))
        {
            EndPrimaryPointer(session, id);
        }
    }

    /// <summary>
    /// 清空所有进行中的多指笔画视觉
    /// </summary>
    public void ClearMultiTouchVisuals( )
    {
        foreach (var session in sessions.Snapshot( ))
        {
            foreach (var pointer in session.Pointers.Values)
            {
                if (pointer.Primary?.Stroke is { } strokeVisual)
                {
                    strokeVisual.Cleanup( );
                }

                pointer.Primary = null;
            }
        }
    }
}
