using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace LightBoard;

// 三张演示卡共用的文案与指位数据，由宿主按当前设置组装
internal sealed record HelpCardRow(string PanCaption, string PanSubtitle, string EraseSubtitle, int EraseFingers);

// 帮助模式的手势演示卡：三张卡的绘制都是纯函数，运动相位由传入的经过时间决定
internal static class HelpGesture
{
    const double CardRadius = 10;
    const double ZoomDurationMs = 2600;
    const double PanWriteDurationMs = 4600;
    const double EraseDurationMs = 3000;

    internal const double CardWidth = 196;
    internal const double CardHeight = 158;
    internal const double CardGap = 18;

    const string ZoomCaption = "两指开合缩放";
    const string ZoomSubtitle = "捏合缩小，张开放大";
    const string EraseCaption = "手掌扫过即擦除";

    static readonly Typeface Font = new("Segoe UI");
    static readonly Brush CardBrush = HelpVisual.MakeBrush("#CC1E2432");
    static readonly Brush BoardBrush = HelpVisual.MakeBrush("#FFF2F2F2");
    static readonly Brush FingerBrush = HelpVisual.MakeBrush("#FF5B9BD5");
    static readonly Brush TextBrush = HelpVisual.MakeBrush("#FFE6E6E6");
    static readonly Brush SubTextBrush = HelpVisual.MakeBrush("#99E6E6E6");
    static readonly Pen CardPen = HelpVisual.MakePen("#33FFFFFF", 1);
    static readonly Pen BoardPen = HelpVisual.MakePen("#22000000", 1);
    static readonly Pen FingerPen = HelpVisual.MakePen("#66FFFFFF", 1.5);
    static readonly Pen PalmPen = HelpVisual.MakePen("#995B9BD5", 2);
    static readonly Pen InkPen = MakeInkPen("#99202833");
    static readonly Pen InkPenFaint = MakeInkPen("#1A202833");
    static readonly double[] StrokeOffsets = [-0.3, 0.0, 0.3];

    // 返回卡片行底部 y，供下方文字说明定位
    internal static double DrawRow(DrawingContext dc, double centerX, double top, HelpCardRow row, double elapsedMs, double dip)
    {
        var left = centerX - (CardWidth * 3 + CardGap * 2) / 2;
        DrawZoom(dc, Chrome(dc, new Rect(left, top, CardWidth, CardHeight), ZoomCaption, ZoomSubtitle, dip), elapsedMs);
        DrawPanWrite(dc, Chrome(dc, new Rect(left + CardWidth + CardGap, top, CardWidth, CardHeight), row.PanCaption, row.PanSubtitle, dip), elapsedMs);
        DrawErase(dc, Chrome(dc, new Rect(left + (CardWidth + CardGap) * 2, top, CardWidth, CardHeight), EraseCaption, row.EraseSubtitle, dip), row.EraseFingers, elapsedMs);
        return top + CardHeight;
    }

    // 画卡片底板与两行文字，返回内部演示区
    static Rect Chrome(DrawingContext dc, Rect card, string caption, string subtitle, double dip)
    {
        dc.DrawRoundedRectangle(CardBrush, CardPen, card, CardRadius, CardRadius);
        var cap = Text(caption, 14, TextBrush, dip);
        var sub = Text(subtitle, 12, SubTextBrush, dip);
        dc.DrawText(cap, new Point(card.Left + (card.Width - cap.Width) / 2, card.Bottom - 50));
        dc.DrawText(sub, new Point(card.Left + (card.Width - sub.Width) / 2, card.Bottom - 24));
        return new Rect(card.Left + 12, card.Top + 12, card.Width - 24, card.Height - 70);
    }

    static void DrawZoom(DrawingContext dc, Rect area, double elapsedMs)
    {
        var p = PingPong(Ease(Loop(elapsedMs, ZoomDurationMs)));
        var cx = area.Left + area.Width / 2;
        var cy = area.Top + area.Height / 2;
        var factor = 0.75 + 0.5 * p;
        var w = area.Width * 0.66 * factor;
        var h = area.Height * 0.72 * factor;
        dc.DrawRoundedRectangle(BoardBrush, BoardPen, new Rect(cx - w / 2, cy - h / 2, w, h), 6, 6);
        var off = w / 2 + 8 + 6 * p;
        Finger(dc, new Point(cx - off, cy - 11));
        Finger(dc, new Point(cx + off, cy + 11));
    }

    // 前段三指并拢随画板平移，后段张开各指留下一笔，收尾淡出后循环
    static void DrawPanWrite(DrawingContext dc, Rect area, double elapsedMs)
    {
        var t = Loop(elapsedMs, PanWriteDurationMs);
        var pan = Ease(Seg(t, 0.04, 0.36));
        var spread = Ease(Seg(t, 0.52, 0.84));
        var cy = area.Top + area.Height / 2;
        var bw = area.Width * 0.5;
        var bh = area.Height * 0.72;
        var bx = area.Left + 12 + pan * (area.Width - bw - 24);
        dc.DrawRoundedRectangle(BoardBrush, BoardPen, new Rect(bx, cy - bh / 2, bw, bh), 6, 6);

        var fx = bx + bw / 2;
        if (spread > 0)
        {
            for (var i = -1; i <= 1; i++)
            {
                dc.DrawLine(InkPen, new Point(fx, cy + i * 10), new Point(fx, cy + i * (10 + 16 * spread)));
            }
        }

        for (var i = -1; i <= 1; i++)
        {
            Finger(dc, new Point(fx, cy + i * (10 + 16 * spread)));
        }
    }

    static void DrawErase(DrawingContext dc, Rect area, int fingers, double elapsedMs)
    {
        var t = Loop(elapsedMs, EraseDurationMs);
        var sweep = Ease(Seg(t, 0.04, 0.68));
        var cx = area.Left + area.Width / 2;
        var cy = area.Top + area.Height / 2;
        var palmX = area.Left - 4 + sweep * (area.Width + 8);
        foreach (var offset in StrokeOffsets)
        {
            var sx = cx + offset * area.Width;
            dc.DrawLine(palmX > sx + 14 ? InkPenFaint : InkPen, new Point(sx, cy - area.Height * 0.3), new Point(sx, cy + area.Height * 0.3));
        }

        dc.DrawEllipse(null, PalmPen, new Point(palmX, cy), 13, 24);
        var mid = (fingers - 1) / 2.0;
        for (var k = 0; k < fingers; k++)
        {
            Finger(dc, new Point(palmX + (k - mid) * 7, cy + (Math.Abs(k - mid) - 1) * 9));
        }
    }

    static Pen MakeInkPen(string hex)
    {
        var pen = new Pen(HelpVisual.MakeBrush(hex), 4.5)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
        };
        pen.Freeze( );
        return pen;
    }

    static FormattedText Text(string s, double size, Brush brush, double dip)
    {
        return new FormattedText(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Font, size, brush, dip);
    }

    static void Finger(DrawingContext dc, Point p)
    {
        dc.DrawEllipse(FingerBrush, FingerPen, p, 6, 6);
    }

    // Loop 把经过时间归一到 0~1，Seg 截取区段进度，Ease 平滑起止，PingPong 往返
    static double Loop(double elapsedMs, double durationMs)
    {
        return elapsedMs % durationMs / durationMs;
    }

    static double Seg(double t, double a, double b)
    {
        return Math.Clamp((t - a) / (b - a), 0, 1);
    }

    static double Ease(double t)
    {
        return t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2;
    }

    static double PingPong(double t)
    {
        return t < 0.5 ? t * 2 : 2 - t * 2;
    }
}
