using System;
using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;

namespace InkCanvasNext;

/// <summary>
/// 调试快照：一次读取全部会话、指针归属与画布状态，供宿主调试浮层渲染
/// </summary>
internal readonly record struct DebugSnapshot(
    DebugTouchSnapshot[] Touches,
    bool IsGestureActive,
    ToolSnapshot Tool,
    bool PenInverted,
    DebugInputSnapshot Input,
    View View,
    Size CanvasSize,
    Size ViewportSize,
    int Strokes,
    int Undo,
    int Redo,
    DebugPenSnapshot Pen,
    DebugSessionSnapshot[] Sessions,
    Point[] LineEraserCursors)
{
    internal bool SameAs(DebugSnapshot other)
    {
        if (Touches.Length != other.Touches.Length
            || Sessions.Length != other.Sessions.Length
            || IsGestureActive != other.IsGestureActive
            || Tool != other.Tool
            || PenInverted != other.PenInverted
            || Input != other.Input
            || View != other.View
            || CanvasSize != other.CanvasSize
            || ViewportSize != other.ViewportSize
            || Strokes != other.Strokes
            || Undo != other.Undo
            || Redo != other.Redo
            || Pen != other.Pen
            || LineEraserCursors.Length != other.LineEraserCursors.Length)
        {
            return false;
        }

        for (var i = 0; i < LineEraserCursors.Length; i++)
        {
            if (LineEraserCursors[i] != other.LineEraserCursors[i])
            {
                return false;
            }
        }

        for (var i = 0; i < Touches.Length; i++)
        {
            if (Touches[i] != other.Touches[i])
            {
                return false;
            }
        }

        for (var i = 0; i < Sessions.Length; i++)
        {
            if (Sessions[i] != other.Sessions[i])
            {
                return false;
            }
        }

        return true;
    }

    internal static DebugPrimarySnapshot? CapturePrimary(PrimaryState? primary, bool stampArmed)
    {
        if (primary is null)
        {
            return null;
        }

        var shape = primary.Shape;
        return new DebugPrimarySnapshot(
            primary.CustomPipeline,
            stampArmed,
            shape?.Kind,
            shape?.PointerId,
            shape?.Start ?? default,
            shape?.End ?? default);
    }

    internal static DebugViewSnapshot? CaptureView(InputSession session)
    {
        if (session.View is not { } view)
        {
            return null;
        }

        var (first, second) = session.Contacts.GetMajorTouches( );
        var distance = first is { } a && second is { } b ? Geometry2D.Distance(a, b) : 0;
        return new DebugViewSnapshot(
            view.LockKind,
            view.InitialScale,
            distance,
            view.PinchDistance0,
            view.PanDisplacement,
            view.PanPoint0,
            view.PanZoomAnchor);
    }

    internal static string JoinPointerIds(InputSession session)
    {
        if (session.Pointers.Count == 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder( );
        var first = true;
        foreach (var id in session.Pointers.Keys)
        {
            if (!first)
            {
                builder.Append(", ");
            }

            builder.Append(id);
            first = false;
        }

        return builder.ToString( );
    }
}

internal readonly record struct DebugTouchSnapshot(
    int Id,
    int Owner,
    TouchKind Kind,
    Point Position,
    Size Size,
    bool Synthetic);

internal readonly record struct DebugInputSnapshot(
    int TouchCount,
    bool MouseDown,
    bool MouseAccepted,
    bool PenDown,
    bool PenAccepted,
    InputKind? StrokeKind,
    bool StylusCaptured);

internal readonly record struct DebugPenSnapshot(
    Color Color,
    double Width,
    double Height,
    StylusTip StylusTip,
    Matrix Transform,
    bool FitToCurve,
    bool IgnorePressure,
    bool IsHighlighter);

internal readonly record struct DebugSessionSnapshot(
    int Index,
    SessionPosition Position,
    ToolSnapshot Tool,
    SessionTraits Traits,
    string PointerIds,
    int Fingers,
    int Palms,
    bool HasPrimaryVisual,
    DebugPrimarySnapshot? Primary,
    DebugEraseSnapshot? Erase,
    DebugViewSnapshot? View,
    DebugSelectionSnapshot? Selection,
    DebugEraserSnapshot? Eraser);

internal readonly record struct DebugPrimarySnapshot(
    bool CustomPipeline,
    bool StampArmed,
    ShapeKind? ShapeKind,
    int? ShapePointerId,
    Point ShapeStart,
    Point ShapeEnd);

internal readonly record struct DebugEraseSnapshot(
    bool AreaEraseUsed,
    bool AreaEraseCycle,
    int ClusterSignature,
    double CycleElapsedMs,
    double FrozenPalmDiameter,
    PalmDebugSnapshot? Palm);

internal readonly record struct DebugEraserSnapshot(
    double Diameter,
    double Scale,
    bool Active,
    bool Recording,
    Point Center);

internal readonly record struct DebugViewSnapshot(
    ViewLockKind LockKind,
    double InitialScale,
    double PinchDistance,
    double PinchDistance0,
    Vector PanDisplacement,
    Point PanPoint0,
    Point PanZoomAnchor);

internal readonly record struct DebugSelectionSnapshot(
    SelectionGesture Gesture,
    SelectionHitResult Handle,
    int? DriverId,
    bool HasSelection,
    int SelectedCount,
    Rect Bounds);

public partial class InkCanvasNext
{
    internal DebugSnapshot CaptureDebugSnapshot( )
    {
        var sessionSnapshots = new DebugSessionSnapshot[sessions.Count];
        for (var i = 0; i < sessions.Count; i++)
        {
            sessionSnapshots[i] = CaptureSessionDebug(i, sessions.All[i]);
        }

        var attributes = DrawingAttributes.DrawingAttributes;
        return new(
            CaptureDebugTouches( ),
            IsGestureActive,
            Snapshot,
            PenInverted,
            new(
                arbiter.TouchCount,
                arbiter.MouseDown,
                arbiter.MouseAccepted,
                arbiter.PenDown,
                arbiter.PenAccepted,
                arbiter.StrokeKind,
                InkHost.IsStylusCaptured),
            new View(CurrentScale, OffsetX, OffsetY),
            CanvasSize,
            ViewportSize,
            Strokes.Count,
            Position,
            RedoDepth,
            new(
                attributes.Color,
                attributes.Width,
                attributes.Height,
                attributes.StylusTip,
                attributes.StylusTipTransform,
                attributes.FitToCurve,
                attributes.IgnorePressure,
                attributes.IsHighlighter),
            sessionSnapshots,
            GetLineEraserCursorPositions( ));
    }

    internal DebugTouchSnapshot[] CaptureDebugTouches( )
    {
        var snapshots = new DebugTouchSnapshot[touches.Count];
        var index = 0;
        foreach (var (id, contact) in touches)
        {
            snapshots[index++] = new(
                id,
                sessions.IndexOf(sessions.Owner(id)),
                contact.Kind,
                contact.Position,
                contact.Size,
                contact.Device is SyntheticTouchDevice);
        }

        return snapshots;
    }

    private DebugSessionSnapshot CaptureSessionDebug(int index, InputSession session)
    {
        var (fingers, palms) = session.Contacts.CountTouches( );
        return new(
            index,
            session.Position,
            session.Tool,
            session.Traits,
            DebugSnapshot.JoinPointerIds(session),
            fingers,
            palms,
            session.HasPrimaryVisual,
            DebugSnapshot.CapturePrimary(session.Primary, session.HasArmedStamp),
            CaptureEraseDebug(session),
            DebugSnapshot.CaptureView(session),
            CaptureSelectionDebug(session),
            session.Eraser is { } eraser
                ? new DebugEraserSnapshot(
                    eraser.Diameter,
                    eraser.Scale,
                    eraser.Active,
                    eraser.Recording,
                    eraser.FeedbackCenter)
                : null);
    }

    private DebugEraseSnapshot? CaptureEraseDebug(InputSession session)
    {
        if (session.Erase is not { } erase)
        {
            return null;
        }

        var elapsed = erase.AreaEraseCycle
            ? Stopwatch.GetElapsedTime(erase.AreaCycleStart).TotalMilliseconds
            : 0;
        return new DebugEraseSnapshot(
            erase.AreaEraseUsed,
            erase.AreaEraseCycle,
            erase.AreaClusterSignature,
            elapsed,
            erase.FrozenPalmDiameter,
            CapturePalmDebug(session));
    }

    private DebugSelectionSnapshot? CaptureSelectionDebug(InputSession session)
    {
        if (session.Kind != BehaviorKind.SelectionTransform)
        {
            return null;
        }

        return new DebugSelectionSnapshot(
            selectionGesture,
            selectionHandle,
            SelectionDriverId,
            selection.HasSelection,
            selection.SelectedStrokes.Count,
            selection.Bounds);
    }
}
