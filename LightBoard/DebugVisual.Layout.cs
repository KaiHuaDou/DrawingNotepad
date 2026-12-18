using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace LightBoard;

internal sealed partial class DebugVisual
{
    private readonly record struct ColumnLayout(double LabelWidth, double ValueWidth, double TitleWidth);

    private static ColumnLayout MeasureColumn(StatusGroup[] groups, double dip)
    {
        double labelWidth = 0, valueWidth = 0, titleWidth = 0;
        foreach (var group in groups)
        {
            var indent = group.Accent >= 0 ? 14 : 0;
            titleWidth = Math.Max(titleWidth, TextWidth(group.Title, StatusFontSize + 1, dip) + indent);

            foreach (var row in group.Rows)
            {
                labelWidth = Math.Max(labelWidth, TextWidth(row.Label, StatusFontSize, dip));
                valueWidth = Math.Max(valueWidth, TextWidth(row.Value, StatusFontSize, dip));
            }
        }

        return new(labelWidth, valueWidth, titleWidth);
    }

    private static double ColumnWidth(ColumnLayout layout)
    {
        return Math.Max(layout.TitleWidth, layout.LabelWidth + StatusLabelGap + layout.ValueWidth);
    }

    private static double ColumnHeight(StatusGroup[] groups)
    {
        var height = 0.0;
        foreach (var group in groups)
        {
            height += StatusTitleHeight + group.Rows.Length * StatusRowHeight + StatusGroupGap;
        }

        return Math.Max(0, height - StatusGroupGap);
    }

    // 左列：标签靠左，数值从固定列起点绘制，标题下的细线等宽
    private static double DrawColumn(DrawingContext dc, StatusGroup[] groups, double x, double y, ColumnLayout layout, double dip)
    {
        var width = ColumnWidth(layout);
        foreach (var group in groups)
        {
            var titleX = x;
            if (group.Accent >= 0)
            {
                dc.DrawEllipse(Palette[group.Accent % Palette.Length], null, new Point(x + 4, y + 12), 4, 4);
                titleX += 14;
            }

            Text(dc, group.Title, StatusFontSize + 1, TextBrush, titleX, y + 3, dip);
            dc.DrawLine(ThinPen, new Point(x, y + StatusTitleHeight - 4), new Point(x + width, y + StatusTitleHeight - 4));
            y += StatusTitleHeight;

            foreach (var row in group.Rows)
            {
                Text(dc, row.Label, StatusFontSize, DimBrush, x, y, dip);
                Text(dc, row.Value, StatusFontSize, TextBrush, x + layout.LabelWidth + StatusLabelGap, y, dip);
                y += StatusRowHeight;
            }

            y += StatusGroupGap;
        }

        return y - StatusGroupGap;
    }

    // 右列：标签靠左，数值靠右到视口边缘；返回整列底边
    private static double DrawColumnRight(DrawingContext dc, StatusGroup[] groups, double right, double top, ColumnLayout layout, double dip)
    {
        var x = right - ColumnWidth(layout);
        var y = top;
        foreach (var group in groups)
        {
            Text(dc, group.Title, StatusFontSize + 1, TextBrush, x, y + 3, dip);
            dc.DrawLine(ThinPen, new Point(x, y + StatusTitleHeight - 4), new Point(right, y + StatusTitleHeight - 4));
            y += StatusTitleHeight;

            foreach (var row in group.Rows)
            {
                Text(dc, row.Label, StatusFontSize, DimBrush, x, y, dip);
                TextRight(dc, row.Value, StatusFontSize, TextBrush, right, y, dip);
                y += StatusRowHeight;
            }

            y += StatusGroupGap;
        }

        return y - StatusGroupGap;
    }

    private void DrawCounts(DrawingContext dc, double dip, double canvasBottom, double runtimeTop)
    {
        // 上下都被占用时优先避让右上画布信息，窗口过矮才会侵入运行时侧栏
        const double halfHeight = 3.5 * CountRowHeight;
        var mid = Math.Max(canvasBottom + 16 + halfHeight, Math.Min(RenderSize.Height / 2, runtimeTop - 40 - halfHeight));
        var right = RenderSize.Width - SideMargin;
        var status = lastStatus;

        CountRight(dc, "帧率", $"{frameMeter.Rate:0.0}", right, mid - 3.5 * CountRowHeight, dip);
        CountRight(dc, "最长帧", $"{frameMeter.LongestFrame:0.0} ms", right, mid - 2.5 * CountRowHeight, dip);
        CountRight(dc, "撤销", $"{status.Undo}", right, mid - 1.5 * CountRowHeight, dip);
        CountRight(dc, "重做", $"{status.Redo}", right, mid - 0.5 * CountRowHeight, dip);
        CountRight(dc, "系统缩放", $"{dip:P0}", right, mid + 0.5 * CountRowHeight, dip);
        CountRight(dc, "1 DIP", $"{dip:0.###} px", right, mid + 1.5 * CountRowHeight, dip);
        CountRight(dc, "渲染", $"Tier {RenderCapability.Tier >> 16}", right, mid + 2.5 * CountRowHeight, dip);
        CountRight(dc, "", $"{RenderOptions.ProcessRenderMode}", right, mid + 3.5 * CountRowHeight, dip);
    }

    private static double TextWidth(string s, double size, double dip)
    {
        return new FormattedText(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Font, size, Brushes.Transparent, dip).Width;
    }

    private static void Text(DrawingContext dc, string s, double size, Brush brush, double x, double y, double dip)
    {
        var ft = new FormattedText(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Font, size, brush, dip);
        dc.DrawText(ft, new Point(x, y));
    }

    private static void TextRight(DrawingContext dc, string s, double size, Brush brush, double right, double y, double dip)
    {
        var ft = new FormattedText(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Font, size, brush, dip);
        dc.DrawText(ft, new Point(right - ft.Width, y));
    }

    private static void CountRight(DrawingContext dc, string label, string value, double x, double y, double dip)
    {
        TextRight(dc, label, 14, DimBrush, x - CountColumnGap, y + 5, dip);
        TextRight(dc, value, 20, TextBrush, x, y, dip);
    }
}
