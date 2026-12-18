using System;
using System.Collections.Generic;
using System.Globalization;

using InkCanvasNext;

namespace LightBoard;

internal sealed partial class DebugVisual
{
    private static StatusGroup[] BuildStatus(DebugSnapshot status)
    {
        var groups = new List<StatusGroup>
        {
            new("总览", BuildOverview(status)),
        };

        foreach (var session in status.Sessions)
        {
            groups.Add(BuildSession(session));
        }

        return [.. groups];
    }

    private static StatusRow[] BuildOverview(DebugSnapshot status)
    {
        var input = status.Input;
        return
        [
            new("Sessions", $"{status.Sessions.Length}"),
            new("Touches", $"{status.Touches.Length}"),
            new("IsGestureActive", YesNo(status.IsGestureActive)),
            new("EditingMode", status.EditingMode.ToString( )),
            new("PenInverted", YesNo(status.PenInverted)),
            new("Arbiter", $"Touch {input.TouchCount} · Mouse {InputStateText(input.MouseDown, input.MouseAccepted)} · Pen {InputStateText(input.PenDown, input.PenAccepted)}"),
            new("StrokeKind", input.StrokeKind?.ToString( ) ?? Dash),
            new("StylusCaptured", YesNo(input.StylusCaptured)),
        ];
    }

    private static StatusGroup BuildSession(DebugSessionSnapshot session)
    {
        var position = session.Position;
        var title = $"会话 #{session.Index} · {position.Kind} · {position.Phase}"
            + (position.Source is { } source ? $" · {source}" : string.Empty);
        var pointers = session.PointerIds.Length == 0
            ? Dash
            : $"{session.PointerIds} · {session.Fingers}F/{session.Palms}P";
        var rows = new List<StatusRow>
        {
            new("Claim", position.Claim.ToString( )),
            new("Pointers", pointers),
            new("BlocksNativeInput", YesNo(session.Traits.BlocksNativeInput)),
            new("OverridesEditing", YesNo(session.Traits.OverridesEditing)),
            new("PalmErase", YesNo(session.Traits.PalmErase)),
            new("AreaEraseHost", YesNo(session.Traits.AreaEraseHost)),
        };

        AppendPrimaryRows(rows, session);
        AppendEraseRows(rows, session);
        AppendViewRows(rows, session);
        AppendSelectionRows(rows, session);
        AppendEraserRows(rows, session);

        return new(title, [.. rows], session.Index);
    }

    private static void AppendPrimaryRows(List<StatusRow> rows, DebugSessionSnapshot session)
    {
        if (session.Primary is not { } primary)
        {
            return;
        }

        rows.Add(new("HasPrimaryVisual", YesNo(session.HasPrimaryVisual)));
        rows.Add(new("CustomPipeline", YesNo(primary.CustomPipeline)));
        rows.Add(new("StampArmed", YesNo(primary.StampArmed)));
        rows.Add(new("Shape", primary.ShapeKind is { } kind
            ? $"{kind} #{primary.ShapePointerId} ({primary.ShapeStart.X:0}, {primary.ShapeStart.Y:0}) → ({primary.ShapeEnd.X:0}, {primary.ShapeEnd.Y:0})"
            : Dash));
    }

    private static void AppendEraseRows(List<StatusRow> rows, DebugSessionSnapshot session)
    {
        if (session.Erase is not { } erase)
        {
            return;
        }

        rows.Add(new("AreaEraseUsed", YesNo(erase.AreaEraseUsed)));
        rows.Add(new("AreaEraseCycle", YesNo(erase.AreaEraseCycle)));
        rows.Add(new("AreaCluster", erase.AreaEraseCycle ? $"#{erase.ClusterSignature} · {erase.CycleElapsedMs:0.0} ms" : Dash));
        rows.Add(new("FrozenDiameter", erase.FrozenPalmDiameter > 0 ? $"{erase.FrozenPalmDiameter:0.#} DIP" : Dash));

        if (erase.Palm is { } palm)
        {
            AppendPalmRows(rows, palm);
        }
    }

    private static void AppendPalmRows(List<StatusRow> rows, PalmDebugSnapshot palm)
    {
        rows.Add(new("PalmCount", $"{palm.PalmCount} · 尺寸 {(palm.HasContactSize ? "有" : "无")}"));
        rows.Add(new("PalmThreshold", $"{palm.MinWidth:0} × {palm.MinHeight:0} DIP"));
        rows.Add(new("LastContact", $"{palm.LastContact.Width:0} × {palm.LastContact.Height:0}"));
        rows.Add(new("PalmCluster", $"{palm.ClusterWidth:0} × {palm.ClusterHeight:0} · 对角 {palm.Diagonal:0}"));
        rows.Add(new("AreaDiameter", $"{palm.AreaDiameter:0.#} DIP"));
        rows.Add(new("EnvelopeDiameter", $"{palm.EnvelopeDiameter:0.#} DIP"));
        rows.Add(new("FinalDiameter", $"{palm.FinalDiameter:0.#} DIP"));
        rows.Add(new("PalmVerdict", palm.IsAreaPalm ? "面积掌擦" : "手掌未接管"));
    }

    private static void AppendViewRows(List<StatusRow> rows, DebugSessionSnapshot session)
    {
        if (session.View is not { } view)
        {
            return;
        }

        rows.Add(new("LockKind", view.LockKind.ToString( )));
        rows.Add(new("InitialScale", $"{view.InitialScale:0.###}"));
        rows.Add(new("PinchDistance", $"{view.PinchDistance:0.0} DIP"));
        rows.Add(new("PinchDistance0", $"{view.PinchDistance0:0.0} DIP"));
        rows.Add(new("PanDisplacement", $"({view.PanDisplacement.X:0.0}, {view.PanDisplacement.Y:0.0}) DIP"));
        rows.Add(new("PanPoint0", $"({view.PanPoint0.X:0.0}, {view.PanPoint0.Y:0.0})"));
        rows.Add(new("PanZoomAnchor", $"({view.PanZoomAnchor.X:0.0}, {view.PanZoomAnchor.Y:0.0})"));
    }

    private static void AppendSelectionRows(List<StatusRow> rows, DebugSessionSnapshot session)
    {
        if (session.Selection is not { } selection)
        {
            return;
        }

        rows.Add(new("Gesture", selection.Gesture.ToString( )));
        rows.Add(new("Handle", selection.Handle.ToString( )));
        rows.Add(new("Driver", selection.DriverId?.ToString( ) ?? Dash));
        rows.Add(new("HasSelection", YesNo(selection.HasSelection)));
        rows.Add(new("Selected", $"{selection.SelectedCount}"));
        rows.Add(new("Bounds", selection.Bounds.IsEmpty
            ? Dash
            : $"({selection.Bounds.X:0}, {selection.Bounds.Y:0}) {selection.Bounds.Width:0} × {selection.Bounds.Height:0}"));
    }

    private static void AppendEraserRows(List<StatusRow> rows, DebugSessionSnapshot session)
    {
        if (session.Eraser is not { } eraser)
        {
            return;
        }

        rows.Add(new("EraserDiameter", $"{eraser.Diameter:0.#} DIP · 缩放 {eraser.Scale:0.##}"));
        rows.Add(new("EraserState", $"Active {YesNo(eraser.Active)} · Recording {YesNo(eraser.Recording)}"));
    }

    private static StatusGroup[] BuildTool(ToolSnapshot tool)
    {
        return
        [
            new("工具快照", [
                new("Mode", tool.Mode.ToString( )),
                new("ShapeKind", tool.ShapeKind.ToString( )),
                new("Stamp", tool.Stamp.ToString( )),
                new("IsReadOnly", YesNo(tool.IsReadOnly)),
                new("IsStamp", YesNo(tool.IsStamp)),
                new("IsSelectionEntry", YesNo(tool.IsSelectionEntry)),
                new("IsSelect", YesNo(tool.IsSelect)),
                new("IsAreaErase", YesNo(tool.IsAreaErase)),
                new("IsShape", YesNo(tool.IsShape)),
                new("IsErase", YesNo(tool.IsErase)),
                new("IsLaser", YesNo(tool.IsLaser)),
                new("EraseByPalm", YesNo(tool.EraseByPalm)),
                new("AllowsMultiDraw", YesNo(tool.AllowsMultiDraw)),
                new("IsCustomTool", YesNo(tool.IsCustomTool)),
                new("WantsPreemptiveCapture", YesNo(tool.WantsPreemptiveCapture)),
            ]),
        ];
    }

    private static StatusGroup[] BuildPen(DebugPenSnapshot pen)
    {
        return
        [
            new("笔触", [
                new("Color", pen.Color.ToString( )),
                new("Width", pen.Width.ToString("0.##", CultureInfo.CurrentCulture)),
                new("Height", pen.Height.ToString("0.##", CultureInfo.CurrentCulture)),
                new("StylusTip", pen.StylusTip.ToString( )),
                new("StylusTipTransform", $"{pen.Transform.M11:0.##}, {pen.Transform.M12:0.##}, {pen.Transform.M21:0.##}, {pen.Transform.M22:0.##}, {pen.Transform.OffsetX:0.##}, {pen.Transform.OffsetY:0.##}"),
                new("FitToCurve", YesNo(pen.FitToCurve)),
                new("IgnorePressure", YesNo(pen.IgnorePressure)),
                new("IsHighlighter", YesNo(pen.IsHighlighter)),
            ]),
        ];
    }

    // 右上角画布信息：尺寸、视口位置与四边余量统一用内容 DIP，便于与画布尺寸直接比较；
    // 余量为负表示视口已越过对应画布边缘
    private static StatusGroup[] BuildCanvasInfo(DebugSnapshot status)
    {
        var scale = Math.Max(status.View.Scale, 1e-6);
        var canvas = status.CanvasSize;
        var viewport = status.ViewportSize;
        var left = status.View.OffsetX / scale;
        var top = status.View.OffsetY / scale;
        var right = canvas.Width - (status.View.OffsetX + viewport.Width) / scale;
        var bottom = canvas.Height - (status.View.OffsetY + viewport.Height) / scale;

        return
        [
            new("画布", [
                new("触点", $"{status.Touches.Length}"),
                new("笔画", $"{status.Strokes}"),
                new("缩放", $"{scale:0.##}×"),
                new("画布大小", $"{canvas.Width:0} × {canvas.Height:0}"),
                new("视口位置", $"({left:0.0}, {top:0.0})"),
                new("距上边缘", $"{top:0.0}"),
                new("距下边缘", $"{bottom:0.0}"),
                new("距左边缘", $"{left:0.0}"),
                new("距右边缘", $"{right:0.0}"),
            ]),
        ];
    }

    private static string InputStateText(bool down, bool accepted)
    {
        if (!down)
        {
            return "空闲";
        }

        return accepted ? "接受" : "拒绝";
    }

    private static string YesNo(bool value)
    {
        return value ? "是" : "否";
    }

    private readonly record struct StatusRow(string Label, string Value);

    private sealed record StatusGroup(string Title, StatusRow[] Rows, int Accent = -1);
}
