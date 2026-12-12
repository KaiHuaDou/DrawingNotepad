using System;
using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

using DependencyPropertyGenerator;

namespace LightBoard;

/// <summary>
/// 粗细滑动条：轨道是一条由细到粗连续变宽的灰条，当前档位由跟随指针的圆角块标出，
/// 块中心的白圆直径等于当前粗细；拖动中即按 <see cref="Step"/> 吸附，抬起后提交该档位
/// </summary>
[DependencyProperty<double>(
    "Minimum",
    DefaultValue = 3.0,
    AffectsMeasure = true,
    AffectsRender = true,
    PropertyXmlDocumentation =
    """
    <summary>
    获取或设置最细档位的粗细，DIP
    </summary>
    """
)]
[DependencyProperty<double>(
    "Maximum",
    DefaultValue = 15.0,
    AffectsMeasure = true,
    AffectsRender = true,
    PropertyXmlDocumentation =
    """
    <summary>
    获取或设置最粗档位的粗细，DIP
    </summary>
    """
)]
[DependencyProperty<double>(
    "Step",
    DefaultValue = 1.0,
    AffectsMeasure = true,
    AffectsRender = true,
    Validate = true,
    PropertyXmlDocumentation =
    """
    <summary>
    获取或设置相邻档位之间的粗细差，DIP；必须大于零
    </summary>
    """
)]
[DependencyProperty<double>(
    "Value",
    DefaultValue = 5.0,
    AffectsRender = true,
    Coerce = true,
    PropertyXmlDocumentation =
    """
    <summary>
    获取或设置当前档位的粗细，DIP；赋值按 <see cref="Step"/> 吸附并夹到 <see cref="Minimum"/> 与 <see cref="Maximum"/> 之间
    </summary>
    """
)]
[DependencyProperty<bool>(
    "Selected",
    DefaultValue = true,
    AffectsRender = true,
    PropertyXmlDocumentation =
    """
    <summary>
    获取或设置是否标出当前档位；为 false 时只画轨道，拖动中仍标出档位
    </summary>
    """
)]
public partial class ThicknessSlider : FrameworkElement
{
    // 可用尺寸无限时按此默认值排版；绘制尺寸一律由实际宽高推导
    private const double DefaultSlotWidth = 26;
    private const double DefaultRowHeight = 52;
    private const double ThumbWidth = 52;
    private const double RadiusRatio = 7.0 / 52;

    // 行高按五段布局：留白、粗细条、间隔、标签行、留白，上下留白均分剩余高度
    private const double TrackBandRatio = 0.26;
    private const double LabelGapRatio = 0.08;

    // 与工具按钮的文字标签同一字号
    private const double LabelFontSize = 12;

    private double? dragValue;

    /// <summary>
    /// 档位数量
    /// </summary>
    public int SlotCount => Math.Max(1, (int) Math.Round((Maximum - Minimum) / Step) + 1);

    /// <summary>
    /// 用户抬起指针时触发，<see cref="Value"/> 已吸附到最近档位；程序赋值不触发
    /// </summary>
    public event EventHandler? ValueChanged;

    /// <summary>
    /// 拖动到指定粗细：按 <see cref="Step"/> 吸附后只移动标出位置与白圆，不改 <see cref="Value"/>
    /// </summary>
    internal void DragTo(double thickness)
    {
        dragValue = Snap(thickness);
        InvalidateVisual( );
    }

    /// <summary>
    /// 结束拖动：提交吸附后的档位并触发 <see cref="ValueChanged"/>；未在拖动中时不做事
    /// </summary>
    internal void ReleaseDrag( )
    {
        if (dragValue is not { } thickness)
        {
            return;
        }

        dragValue = null;

        // SetCurrentValue 对这种带 coercion 的属性会拿旧值当基值，连续选档时新值会被吞掉
        Value = thickness;
        ValueChanged?.Invoke(this, EventArgs.Empty);
        InvalidateVisual( );
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? SlotCount * DefaultSlotWidth : availableSize.Width;

        // 横向铺满可用宽度，纵向不超过默认行高：父级给的高度往往是整行或整屏，撑满会把容器拉高
        return new Size(width, Math.Min(availableSize.Height, DefaultRowHeight));
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        var height = RenderSize.Height;
        if (height <= 0)
        {
            return;
        }

        // 空白处也要能命中，否则轨道两侧点不到
        drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));

        var thickness = dragValue ?? Value;
        var label = CreateLabel(thickness, TryFindResource("ChromeForegroundBrush") as Brush ?? Brushes.Transparent);
        var band = BandOf(height, label.Height);

        if (TryFindResource("ChromeTextBrush") is Brush track)
        {
            drawingContext.DrawGeometry(track, null, TrackGeometry(band));
        }

        // 拖动中即使没有可选中的共同档位也要标出，否则改粗细时看不到蓝底与标签
        if (!Selected && dragValue is null)
        {
            return;
        }

        DrawThumb(drawingContext, band, height, thickness, label);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);

        if (!CaptureMouse( ))
        {
            return;
        }

        DragTo(ValueAt(e.GetPosition(this).X));
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed)
        {
            DragTo(ValueAt(e.GetPosition(this).X));
        }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        ReleaseMouseCapture( );
        ReleaseDrag( );
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);

        // 捕获被系统收回时按当前拖动位置收尾
        ReleaseDrag( );
    }

    private partial double CoerceValue(double? value)
    {
        return Snap(value ?? Minimum);
    }

    // 吸附到以 Minimum 为起点的整数步长网格
    private double Snap(double thickness)
    {
        var minimum = Math.Round(Minimum);
        var maximum = Math.Max(minimum, Math.Round(Maximum));
        var snapped = minimum + Math.Round((thickness - minimum) / Step) * Step;

        return Math.Clamp(snapped, minimum, maximum);
    }

    private static partial bool IsStepValid(double? value)
    {
        return value is > 0;
    }

    // 轨道两端各留半个标出块，指针走到端点时标出块仍完整落在控件内
    private double TrackLeft => Math.Min(ThumbWidth / 2, RenderSize.Width / 2);

    private double TrackRight => Math.Max(TrackLeft, RenderSize.Width - ThumbWidth / 2);

    private double XAt(double thickness)
    {
        var span = Maximum - Minimum;
        var ratio = span <= 0 ? 0 : Math.Clamp((thickness - Minimum) / span, 0, 1);

        return TrackLeft + (TrackRight - TrackLeft) * ratio;
    }

    private double ValueAt(double x)
    {
        var span = TrackRight - TrackLeft;
        if (span <= 0)
        {
            return Minimum;
        }

        return Minimum + Math.Clamp((x - TrackLeft) / span, 0, 1) * (Maximum - Minimum);
    }

    // 圆点半径等于粗细的一半，白圆区不足时按半区高截断
    private static double RadiusOf(double thickness, double diameter)
    {
        return Math.Min(Math.Max(0.5, thickness / 2), diameter / 2);
    }

    // 五段依次排开：留白、粗细条、间隔、标签行、留白，上下留白均分剩余高度
    private static Band BandOf(double height, double labelHeight)
    {
        var trackBand = height * TrackBandRatio;
        var gap = height * LabelGapRatio;
        var margin = Math.Max(0, (height - trackBand - gap - labelHeight) / 2);

        return new Band(margin + trackBand / 2, trackBand, margin + trackBand + gap);
    }

    private StreamGeometry TrackGeometry(Band band)
    {
        var thin = RadiusOf(Minimum, band.Diameter);
        var thick = RadiusOf(Maximum, band.Diameter);
        var left = TrackLeft;
        var right = TrackRight;

        var geometry = new StreamGeometry( );

        using (var context = geometry.Open( ))
        {
            context.BeginFigure(new Point(left, band.Center - thin), isFilled: true, isClosed: true);
            context.LineTo(new Point(right, band.Center - thick), isStroked: false, isSmoothJoin: false);
            context.ArcTo(new Point(right, band.Center + thick), new Size(thick, thick), 0, isLargeArc: false, SweepDirection.Clockwise, isStroked: false, isSmoothJoin: false);
            context.LineTo(new Point(left, band.Center + thin), isStroked: false, isSmoothJoin: false);
            context.ArcTo(new Point(left, band.Center - thin), new Size(thin, thin), 0, isLargeArc: false, SweepDirection.Clockwise, isStroked: false, isSmoothJoin: false);
        }

        geometry.Freeze( );
        return geometry;
    }

    private void DrawThumb(DrawingContext drawingContext, Band band, double height, double thickness, FormattedText label)
    {
        var center = XAt(thickness);
        var thumb = TryFindResource("ChromeSelectedBrush") as Brush;
        var dot = TryFindResource("ChromeForegroundBrush") as Brush;
        var corner = Math.Min(height * RadiusRatio, ThumbWidth / 2);
        var radius = RadiusOf(thickness, band.Diameter);

        drawingContext.DrawRoundedRectangle(
            thumb,
            null,
            new Rect(center - ThumbWidth / 2, 0, ThumbWidth, height),
            corner,
            corner);

        drawingContext.DrawEllipse(dot, null, new Point(center, band.Center), radius, radius);

        DrawLabel(drawingContext, label, center, band.LabelTop);
    }

    // 数字标签贴在标签行顶端并随标出块横移，靠近控件两端时夹到控件内
    private void DrawLabel(DrawingContext drawingContext, FormattedText label, double center, double top)
    {
        var left = Math.Clamp(center - label.Width / 2, 0, Math.Max(0, RenderSize.Width - label.Width));

        drawingContext.DrawText(label, new Point(left, top));
    }

    // 标签行高度取文字行框高度，行框不留额外空白，上下留白才与视觉一致
    private FormattedText CreateLabel(double thickness, Brush brush)
    {
        var typeface = new Typeface(
            TextElement.GetFontFamily(this),
            TextElement.GetFontStyle(this),
            TextElement.GetFontWeight(this),
            TextElement.GetFontStretch(this));

        return new FormattedText(
            Snap(thickness).ToString("0.##", CultureInfo.CurrentCulture),
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            LabelFontSize,
            brush,
            VisualTreeHelper.GetDpi(this).PixelsPerDip);
    }

    private readonly record struct Band(double Center, double Diameter, double LabelTop);
}
