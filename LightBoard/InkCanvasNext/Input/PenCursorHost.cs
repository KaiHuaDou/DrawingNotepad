using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace InkCanvasNext;

// 笔尖悬停圆环与线擦光标：画在视口覆盖层上，窗口失活时隐藏并放弃在途笔接触
public partial class InkCanvasNext
{
    private const double LineEraserCursorDiameter = 20;

    private static readonly Pen LineEraserOuterPen = CreateLineEraserPen(0x1E, 0x1E, 0x1E, 3);
    private static readonly Pen LineEraserInnerPen = CreateLineEraserPen(0xE6, 0xE6, 0xE6, 1);

    private readonly VisualCanvas lineEraserLayer;
    private readonly DrawingVisual lineEraserVisual;
    private bool lineEraserDrawn;
    private Window? penCursorWindow;
    private readonly PenCursor penCursor;

    private static Pen CreateLineEraserPen(byte red, byte green, byte blue, double thickness)
    {
        var brush = new SolidColorBrush(Color.FromRgb(red, green, blue));
        brush.Freeze( );
        var pen = new Pen(brush, thickness);
        pen.Freeze( );
        return pen;
    }

    /// <summary>
    /// 笔在范围内悬停时更新圆环；触摸、鼠标或按下期间不显示
    /// </summary>
    private void UpdatePenCursor(Point position)
    {
        if (!options.Pen.HoverCursor
            || !penInRange
            || arbiter.PenDown
            || arbiter.MouseDown
            || touches.Count > 0
            || position.X < 0
            || position.Y < 0
            || position.X > ActualWidth
            || position.Y > ActualHeight)
        {
            HidePenCursor( );
            return;
        }

        penCursor.Show(position, PenAttributes.Width * CurrentScale);
    }

    private void HidePenCursor( )
    {
        penCursor.Hide( );
    }

    private void RenderLineEraserCursors( )
    {
        var hasCursor = false;
        foreach (var session in sessions.All)
        {
            if (session.StrokeEraser is not null && session.Contacts.Count > 0)
            {
                hasCursor = true;
                break;
            }
        }

        if (!hasCursor && !lineEraserDrawn)
        {
            return;
        }

        lineEraserDrawn = hasCursor;
        using var dc = lineEraserVisual.RenderOpen( );
        if (!hasCursor)
        {
            return;
        }

        const double radius = LineEraserCursorDiameter / 2;
        foreach (var session in sessions.All)
        {
            if (session.StrokeEraser is null || session.Contacts.Count == 0)
            {
                continue;
            }

            foreach (var contact in session.Contacts.Values)
            {
                var position = contact.Position;
                if (position.X < 0
                    || position.Y < 0
                    || position.X > ActualWidth
                    || position.Y > ActualHeight)
                {
                    break;
                }

                dc.DrawEllipse(null, LineEraserOuterPen, position, radius, radius);
                dc.DrawEllipse(null, LineEraserInnerPen, position, radius, radius);
                break;
            }
        }
    }

    internal Point[] GetLineEraserCursorPositions( )
    {
        var positions = new List<Point>( );
        foreach (var session in sessions.All)
        {
            if (session.StrokeEraser is null || session.Contacts.Count == 0)
            {
                continue;
            }

            foreach (var contact in session.Contacts.Values)
            {
                var position = contact.Position;
                if (position.X >= 0
                    && position.Y >= 0
                    && position.X <= ActualWidth
                    && position.Y <= ActualHeight)
                {
                    positions.Add(position);
                }

                break;
            }
        }

        return [.. positions];
    }

    private void HideLineEraserCursor( )
    {
        lineEraserDrawn = false;
        using var dc = lineEraserVisual.RenderOpen( );
    }

    /// <summary>
    /// 订阅窗口失活：圆环在窗口失活后不能留在屏幕上
    /// </summary>
    private void HookPenCursorWindow( )
    {
        var window = Window.GetWindow(this);

        if (ReferenceEquals(window, penCursorWindow))
        {
            return;
        }

        UnhookPenCursorWindow( );
        penCursorWindow = window;

        penCursorWindow?.Deactivated += PenCursorWindowDeactivated;
    }

    private void UnhookPenCursorWindow( )
    {
        penCursorWindow?.Deactivated -= PenCursorWindowDeactivated;
        penCursorWindow = null;
    }

    private void PenCursorWindowDeactivated(object? sender, EventArgs e)
    {
        HidePenCursor( );
        CancelStrokeErasers( );

        if (arbiter.PenDown || PenPointer.IsDown)
        {
            ResetTouchState( );
        }
    }
}
