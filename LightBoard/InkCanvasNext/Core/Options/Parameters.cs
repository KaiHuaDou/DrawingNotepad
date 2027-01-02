using System;
using System.Windows.Media;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    /// <summary>
    /// 构造期选项，取值已由选项类型收拢
    /// </summary>
    internal readonly InkCanvasNextOptions options;

    // 画布与视图

    /// <summary>
    /// 缩放下限
    /// </summary>
    public const double MinScale = 0.1;

    /// <summary>
    /// 缩放上限
    /// </summary>
    public const double MaxScale = 10.0;

    /// <summary>
    /// 滚轮与缩放命令的单次缩放倍率
    /// </summary>
    public const double WheelZoomFactor = 1.1;

    /// <summary>
    /// 内容 DIP，乘 Scale 后为视口位移
    /// </summary>
    public const double ScrollStep = 25;

    /// <summary>
    /// 滚轮一格的事件增量；高精度滚轮上报更小的值
    /// </summary>
    public const double WheelDelta = 120;

    // 手势

    /// <summary>
    /// 多指笔画触点的默认压感
    /// </summary>
    public const float DefaultPressure = 0.5f;

    /// <summary>
    /// 双指缩放倍数相对起点的偏离阈值，超过后中点位移不锁定缩放
    /// </summary>
    internal const double PinchIntentScale = 0.1;

    // 选区

    /// <summary>
    /// 手柄命中半径，视口 DIP，使用时除以缩放转内容
    /// </summary>
    public const double HandleHitRadius = 24;

    /// <summary>
    /// 旋转手柄命中半径，视口 DIP，使用时除以缩放转内容
    /// </summary>
    public const double RotateHitScreenRadius = 28;

    /// <summary>
    /// 视口 DIP^2，使用时除以缩放平方转内容
    /// </summary>
    public const double LassoPointDistance2 = 16;

    /// <summary>
    /// 笔画点落入套索的百分比阈值（0~100）
    /// </summary>
    public const int LassoHitPercentage = 50;

    /// <summary>
    /// 手柄单轴缩放因子的绝对值下限（相对手势起点，无量纲），跨过零时内容在该轴上保持最小比例
    /// </summary>
    public const double MinSelectionScale = 0.05;

    /// <summary>
    /// 拖动选区越过起点的最小位移，视口 DIP
    /// </summary>
    public const double SelectionMoveThreshold = 6;

    /// <summary>
    /// 缩放手柄跨过锚点时的磁滞窗口，视口 DIP
    /// </summary>
    public const double FlipHysteresis = 8;

    /// <summary>
    /// 选框短边小于此值时内部按下归拖动，视口 DIP
    /// </summary>
    public const double SmallSelectionScreenSize = 48;

    /// <summary>
    /// 大框内距边此值以内按下仍归手柄，视口 DIP
    /// </summary>
    public const double HandleInnerGrab = 12;

    /// <summary>
    /// 旋转吸附的步长，度
    /// </summary>
    public const double RotateSnapStep = 15;

    /// <summary>
    /// 旋转吸附的容差，度
    /// </summary>
    public const double RotateSnapTolerance = 3;

    /// <summary>
    /// 方向键微调步长，视口 DIP
    /// </summary>
    public const double SelectionArrowStep = 1;

    /// <summary>
    /// Shift 加方向键的微调步长，视口 DIP
    /// </summary>
    public const double SelectionArrowStepShift = 10;

    /// <summary>
    /// 复制副本相对原选区的偏移，视口 DIP
    /// </summary>
    public const double SelectionDuplicateOffset = 10;

    // 形状

    /// <summary>
    /// 内容 DIP
    /// </summary>
    public const double ShapeMinStrokeWidth = 1.0;

    /// <summary>
    /// 内容 DIP
    /// </summary>
    public const double ShapeCommitMinDistance = 4;

    /// <summary>
    /// 虚线形状的实段长度，内容 DIP
    /// </summary>
    public const double ShapeDashLength = 16;

    /// <summary>
    /// 虚线形状的间隔长度，内容 DIP
    /// </summary>
    public const double ShapeDashGap = 10;

    /// <summary>
    /// 圆形近似的线段数
    /// </summary>
    public const int CircleSegments = 64;

    /// <summary>
    /// 双曲线参数方程自变量 t 的上限（对称取 -t ~ t），控制两支曲线的延伸范围
    /// </summary>
    public const double HyperbolaMaxParameter = 2.0;

    /// <summary>
    /// 抛物线参数方程自变量 t 的上限（对称取 -t ~ t），控制曲线沿轴延伸 4 倍焦距
    /// </summary>
    public const double ParabolaMaxParameter = 2.0;

    /// <summary>
    /// 圆锥与圆柱底面椭圆的纵半轴与横半轴之比
    /// </summary>
    public const double SolidRimRatio = 0.3;

    /// <summary>
    /// 正方体深度偏移相对外接矩形短边之比，取 1/3 时斜二测深度棱恰为可见棱长之半
    /// </summary>
    public const double CubeDepthRatio = 1.0 / 3;

    /// <summary>
    /// 箭头头部长度相对箭杆长度的比例
    /// </summary>
    public const double ArrowHeadLengthFactor = 0.25;

    /// <summary>
    /// 内容 DIP
    /// </summary>
    public const double ArrowHeadMaxLength = 24;

    /// <summary>
    /// 箭翼相对箭杆的夹角，弧度
    /// </summary>
    public const double ArrowHeadAngle = Math.PI / 6;

    /// <summary>
    /// 直线与箭头按住 Shift 时的角度吸附步长，弧度
    /// </summary>
    public const double ShapeSnapAngle = Math.PI / 4;
}

internal sealed partial class SelectionVisual
{
    internal const double HandleRadius = 7; // 视口 DIP，绘制时除以缩放转内容

    internal const double RotateScreenRadius = 10; // 视口 DIP
    internal const double RotateGapAboveSelection = 18; // 视口 DIP，使用时除以缩放转内容

    internal const double HaloWidthFactor = 2.4;
    internal const byte HaloAlpha = 120; // 0~255
    internal const byte BorderAlpha = 235; // 0~255
    internal const double BorderWidth = 2.0; // 视口 DIP，绘制时除以缩放转内容
    internal const double LassoWidth = 2.0; // 视口 DIP，绘制时除以缩放转内容
    internal static readonly double[] LassoDashPattern = [4, 3]; // 视口 DIP，绘制时除以缩放转内容

    private static readonly Color AccentColor = Color.FromRgb(0x4C, 0x8B, 0xF5);

    private static readonly SolidColorBrush HaloBrush = CreateAccentBrush(HaloAlpha);
    private static readonly SolidColorBrush BorderBrush = CreateAccentBrush(BorderAlpha);
    private static readonly SolidColorBrush LassoBrush = CreateAccentBrush(0xFF);

    private static SolidColorBrush CreateAccentBrush(byte alpha)
    {
        var brush = new SolidColorBrush(Color.FromArgb(alpha, AccentColor.R, AccentColor.G, AccentColor.B));
        brush.Freeze( );
        return brush;
    }
}

internal sealed partial class StrokeVisual
{
    internal const double HighlighterOpacity = 0.5;
}
