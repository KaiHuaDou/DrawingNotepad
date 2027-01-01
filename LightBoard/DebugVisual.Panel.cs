using System;
using System.Windows;
using System.Windows.Media;

using InkCanvasNext;

using static InkCanvasNext.InkCanvasNext;

namespace LightBoard;

internal sealed partial class DebugVisual
{
    // 值文本列固定在 590：线段起点 470，可用长度留出间距
    private const double MaxThresholdLineLength = 112;

    private void DrawRadii(DrawingContext dc, double dip)
    {
        var eraserRadius = canvas.EraserDiameter / 2;
        var center = new Point(120, 180);
        dc.DrawLine(ThinPen, new Point(center.X, center.Y), new Point(center.X + eraserRadius, center.Y));
        Circle(dc, center, SelectionVisual.HandleRadius, RowPens[0]);
        Circle(dc, center, SelectionVisual.RotateScreenRadius, RowPens[1]);
        Circle(dc, center, HandleHitRadius, RowPens[2]);
        Circle(dc, center, RotateHitScreenRadius, RowPens[3]);
        Circle(dc, center, eraserRadius, RowPens[4]);
        dc.DrawEllipse(TextBrush, null, center, 2, 2);

        Legend(dc, 0, $"HandleRadius = {SelectionVisual.HandleRadius:0.#} DIP", 96, dip);
        Legend(dc, 1, $"RotateScreenRadius = {SelectionVisual.RotateScreenRadius:0.#} DIP", 122, dip);
        Legend(dc, 2, $"HandleHitRadius = {HandleHitRadius:0.#} DIP", 148, dip);
        Legend(dc, 3, $"RotateHitScreenRadius = {RotateHitScreenRadius:0.#} DIP", 174, dip);
        Legend(dc, 4, $"EraserDiameter/2 = {eraserRadius:0.#} DIP", 200, dip);
    }

    private void DrawDistances(DrawingContext dc, double dip)
    {
        DistanceRow(dc, 0, 96, "LassoPointDistance", $"{Math.Sqrt(LassoPointDistance2):0.#} DIP", Math.Sqrt(LassoPointDistance2), false, dip);
        DistanceRow(dc, 1, 122, "SelectionToolbarGap", $"{SelectionToolbarGap:0.#} DIP", SelectionToolbarGap, false, dip);
        DistanceRow(dc, 2, 148, "PinchLockDistance", ThresholdText(canvas.options.PinchLockDistance), canvas.options.PinchLockDistance, false, dip);
        DistanceRow(dc, 3, 174, "PanZoomDisplaceThreshold", ThresholdText(canvas.options.PanZoomDisplaceThreshold), canvas.options.PanZoomDisplaceThreshold, false, dip);
        DistanceRow(dc, 4, 200, "RotateGapAboveSelection", $"{SelectionVisual.RotateGapAboveSelection:0.#} DIP", SelectionVisual.RotateGapAboveSelection, false, dip);
        var spacing = canvas.options.TouchSpacingThreshold;
        DistanceRow(dc, 5, 226, "DistanceThreshold", ThresholdText(spacing), Math.Min(spacing, MaxThresholdLineLength), spacing > MaxThresholdLineLength, dip);
    }

    // 边缘热区：在视口上下左右各阈值距离处画红色虚线
    private void DrawEdgeScrollZones(DrawingContext dc)
    {
        var viewport = lastStatus.ViewportSize;
        if (viewport.Width <= 0 || viewport.Height <= 0)
        {
            return;
        }

        var top = canvas.options.EdgeScrollTopThreshold;
        var bottom = canvas.options.EdgeScrollBottomThreshold;
        var left = canvas.options.EdgeScrollLeftThreshold;
        var right = canvas.options.EdgeScrollRightThreshold;
        dc.DrawLine(EdgeScrollPen, new Point(0, top), new Point(viewport.Width, top));
        dc.DrawLine(EdgeScrollPen, new Point(0, viewport.Height - bottom), new Point(viewport.Width, viewport.Height - bottom));
        dc.DrawLine(EdgeScrollPen, new Point(left, 0), new Point(left, viewport.Height));
        dc.DrawLine(EdgeScrollPen, new Point(viewport.Width - right, 0), new Point(viewport.Width - right, viewport.Height));
    }

    private static void Circle(DrawingContext dc, Point center, double radius, Pen pen)
    {
        dc.DrawEllipse(null, pen, center, radius, radius);
    }

    private static void Legend(DrawingContext dc, int palette, string title, double y, double dip)
    {
        dc.DrawEllipse(Palette[palette], null, new Point(196, y + 7), 4, 4);
        Text(dc, title, 13, TextBrush, 210, y, dip);
    }

    private static void DistanceRow(DrawingContext dc, int palette, double y, string name, string value, double length, bool dashed, double dip)
    {
        var pen = dashed ? DashPen : RowPens[palette];
        dc.DrawLine(pen, new Point(470, y + 10), new Point(470 + length, y + 10));
        dc.DrawLine(pen, new Point(470, y + 4), new Point(470, y + 16));
        dc.DrawLine(pen, new Point(470 + length, y + 4), new Point(470 + length, y + 16));
        Text(dc, $"{name} = {value}", 13, TextBrush, 590, y, dip);
    }

    private static string ThresholdText(double threshold)
    {
        return threshold > MaxThresholdLineLength ? $"≈ {threshold:0.#} DIP" : $"{threshold:0.#} DIP";
    }
}
