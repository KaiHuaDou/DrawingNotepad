using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private readonly VisualCanvas multiTouchCanvas = new( );

    internal bool AwaitsMultiTouchFrame { get; private set; }

    internal int MultiTouchVisualCount => multiTouchCanvas.VisualCount;

    private void StartPrimaryStroke(PrimaryState primary, int touchId, Point canvasPoint)
    {
        if (!Snapshot.AllowsMultiDraw || Snapshot.IsShape || Snapshot.IsStamp || Snapshot.IsLaser)
        {
            return;
        }

        var attributes = InnerCanvas.DefaultDrawingAttributes.Clone( );
        var initialPoint = new StylusPoint(canvasPoint.X, canvasPoint.Y, DefaultPressure);
        var strokeVisual = new StrokeVisual(attributes, initialPoint, Taper.Effective(options.Taper, attributes))
        {
            VisualCanvas = multiTouchCanvas
        };

        primary.Pointers[touchId] = new PrimaryPointer { Stroke = strokeVisual };
        strokeVisual.Redraw( );
    }

    /// <summary>
    /// 主操作进入自绘输出时为全部在屏手指启动各自输出
    /// </summary>
    private void StartPrimaryOutputs(PrimaryState primary)
    {
        if (Snapshot.IsShape || Snapshot.IsStamp)
        {
            return;
        }

        if (Snapshot.IsLaser)
        {
            foreach (var (id, contact) in touches)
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

        foreach (var (id, contact) in touches)
        {
            if (contact.IsPalm)
            {
                continue;
            }

            if (primary.Pointers.TryGetValue(id, out var output) && output.Stroke is not null)
            {
                continue;
            }

            StartPrimaryStroke(primary, id, contact.Device.GetTouchPoint(InnerCanvas).Position);
        }
    }

    /// <summary>
    /// 迁入多指输出或掌擦前保住原生在绘笔画
    /// InkCanvas 切换编辑模式丢弃在绘笔画；continues 为 true 时收笔处不渐细，末端由多指笔画续接
    /// </summary>
    private void HandOffDrawingStroke(InputSession? from, bool continues = false)
    {
        if (from is { Kind: BehaviorKind.Primary }
            or { Kind: BehaviorKind.Erase, Erase.Source: EraseSource.Tool })
        {
            InnerCanvas.CommitStroke(continues);
        }
    }

    /// <summary>
    /// 手指转为手掌：放弃其输出，不留下墨迹也不继续生长
    /// </summary>
    private void CancelMultiTouchStroke(int touchId)
    {
        if (Session?.Primary is not { } primary
            || !primary.Pointers.Remove(touchId, out var output))
        {
            return;
        }

        if (output.Stroke is not { } strokeVisual)
        {
            return;
        }

        strokeVisual.Cleanup( );

        if (!HasPrimaryVisual(primary))
        {
            UnhookMultiTouchFrame( );
        }
    }

    private bool ContinueMultiTouchStroke(int touchId, Point canvasPoint)
    {
        if (Session?.Primary is not { } primary
            || !primary.Pointers.TryGetValue(touchId, out var output)
            || output.Stroke is not { } strokeVisual)
        {
            return false;
        }

        strokeVisual.Add(new StylusPoint(canvasPoint.X, canvasPoint.Y, DefaultPressure));
        HookMultiTouchFrame( );
        return true;
    }

    private bool EndPrimaryPointer(PrimaryState primary, int touchId)
    {
        if (!primary.Pointers.Remove(touchId, out var output))
        {
            return false;
        }

        if (output.Stroke is not { } strokeVisual)
        {
            return false;
        }

        var stroke = strokeVisual.BuildStroke( );
        if (stroke is not null)
        {
            InnerCanvas.Strokes.Add(stroke);
        }

        strokeVisual.Cleanup( );

        if (!HasPrimaryVisual(primary))
        {
            UnhookMultiTouchFrame( );
        }

        return true;
    }

    private void EndMultiTouch(PrimaryState primary)
    {
        foreach (var id in primary.Pointers.Keys.ToArray( ))
        {
            EndPrimaryPointer(primary, id);
        }
    }

    private static bool HasPrimaryVisual(PrimaryState primary)
    {
        foreach (var output in primary.Pointers.Values)
        {
            if (output.Stroke is not null)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 清空所有进行中的多指笔画视觉
    /// </summary>
    public void ClearMultiTouchVisuals( )
    {
        if (Session?.Primary is { } primary)
        {
            foreach (var id in primary.Pointers.Keys.ToArray( ))
            {
                if (primary.Pointers.TryGetValue(id, out var output) && output.Stroke is { } strokeVisual)
                {
                    strokeVisual.Cleanup( );
                    primary.Pointers.Remove(id);
                }
            }
        }

        UnhookMultiTouchFrame( );
    }

    private void HookMultiTouchFrame( )
    {
        if (AwaitsMultiTouchFrame)
        {
            return;
        }

        AwaitsMultiTouchFrame = true;
        CompositionTarget.Rendering += MultiTouchFrame;
    }

    private void UnhookMultiTouchFrame( )
    {
        if (!AwaitsMultiTouchFrame)
        {
            return;
        }

        AwaitsMultiTouchFrame = false;
        CompositionTarget.Rendering -= MultiTouchFrame;
    }

    /// <summary>
    /// 帧节拍：一帧内到达的触点合并成一次几何重建
    /// </summary>
    private void MultiTouchFrame(object? o, EventArgs e)
    {
        if (Session?.Primary is not { } primary)
        {
            UnhookMultiTouchFrame( );
            return;
        }

        var redrawn = false;

        foreach (var output in primary.Pointers.Values)
        {
            if (output.Stroke is not { } strokeVisual || !strokeVisual.NeedsRedraw)
            {
                continue;
            }

            strokeVisual.Redraw( );
            redrawn = true;
        }

        if (!redrawn)
        {
            UnhookMultiTouchFrame( );
        }
    }
}
