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

                Laser.Start(id, InnerCanvas.DefaultDrawingAttributes, contact.CanvasPoint(InnerCanvas));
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

            StartPrimaryStroke(session, id, contact.CanvasPoint(InnerCanvas));
        }
    }

    /// <summary>
    /// 统一进入自绘主操作输出：保住原生在绘笔画、切换编辑模式并启动会话内全部手指的自绘输出
    /// </summary>
    private void EnterCustomPrimaryPipeline(InputSession session, PrimaryState primary, SessionPosition? from)
    {
        InnerCanvas.HandOffStroke(from, continues: true);
        ReleaseAll(session);
        InnerCanvas.EditingMode = InkCanvasEditingMode.None;
        InnerCanvas.ClearWet( );
        session.CaptureAll(InnerCanvas);
        StartPrimaryOutputs(session);
        primary.CustomPipeline = true;

        if (Snapshot.IsStamp)
        {
            primary.StampArmed = false;
        }
    }

    /// <summary>
    /// 清空所有进行中的多指笔画视觉
    /// </summary>
    public void ClearMultiTouchVisuals( )
    {
        foreach (var session in sessions.Snapshot( ))
        {
            session.ClearPrimaryOutputs( );
        }
    }
}
