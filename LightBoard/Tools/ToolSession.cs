using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;

using InkCanvasNext;

namespace LightBoard;

/// <summary>
/// 工具状态：画笔预设、画布当前工具与自动回退。与窗口无关，同一份行为供主窗口与批注栏共用
/// </summary>
internal sealed partial class ToolSession
{
    // 荧光笔的外观档：进荧光笔时整体替换画笔预设
    internal const double HighlighterWidth = 36;

    internal static readonly Color HighlighterColor = Colors.Yellow;

    internal static readonly Color LaserColor = Color.FromRgb(0xFF, 0x43, 0x45);

    private readonly InkCanvasNext.InkCanvasNext canvas;

    private DrawingAttributes pen;
    private bool shapeKeep;

    internal InkCanvasNext.InkCanvasNext Canvas => canvas;

    public ToolSession(InkCanvasNext.InkCanvasNext canvas, DrawingAttributes initialPen)
    {
        this.canvas = canvas;
        pen = initialPen;

        AutoRevert = SettingsStore.Current.EffectiveToolAutoRevert;
        AutoRevertCount = SettingsStore.Current.EffectiveToolAutoRevertCount;
        ShowRevertCount = SettingsStore.Current.EffectiveShowRevertCount;

        canvas.OperationCompleted += CanvasOperationCompleted;
        canvas.SelectionChanged += CanvasSelectionChanged;

        // 初始工具是画笔，画笔预设由构造参数决定
        canvas.DrawingAttributes = canvas.DrawingAttributes with
        {
            DrawingAttributes = pen,
            Mode = InkCanvasNextMode.Ink,
            Stamp = StampAction.None
        };

        canvas.DrawingAttributesChanged += CanvasDrawingAttributesChanged;

        TrackIdentity( );
        UpdateRevertLabel( );
    }

    /// <summary>
    /// 工具态变化：画布工具或选区变化后触发，宿主据此把状态渲染回控件
    /// </summary>
    public event EventHandler? Changed;

    public InkCanvasNextMode Mode => canvas.DrawingAttributes.Mode;

    public StampAction Stamp => canvas.DrawingAttributes.Stamp;

    /// <summary>
    /// 当前形状；点选已激活的形状回画笔
    /// </summary>
    public ShapeKind Shape
    {
        get => canvas.DrawingAttributes.ShapeKind;
        set
        {
            shapeKeep = false;

            var tool = canvas.DrawingAttributes;
            var active = tool.Mode == InkCanvasNextMode.Shape && tool.ShapeKind == value;

            canvas.DrawingAttributes = tool with
            {
                Mode = active ? InkCanvasNextMode.Ink : InkCanvasNextMode.Shape,
                ShapeKind = value,
                Stamp = StampAction.None,
                DrawingAttributes = pen
            };
        }
    }

    /// <summary>
    /// 本次形状激活是否保持：双击形状按钮固定后不再自动回退
    /// </summary>
    public bool ShapeKeep
    {
        get => shapeKeep;
        set
        {
            var kept = value && canvas.DrawingAttributes.Mode == InkCanvasNextMode.Shape;
            if (kept == shapeKeep)
            {
                return;
            }

            shapeKeep = kept;
            OnChanged( );
        }
    }

    /// <summary>
    /// 形状按钮第二次按下：下一次 Click 抬起时固定形状
    /// </summary>
    public bool ShapeDoubleClick { get; set; }

    /// <summary>
    /// 双击固定形状：进入该形状且本次激活不自动回退
    /// </summary>
    public void PinShape(ShapeKind kind)
    {
        shapeKeep = false;

        var tool = canvas.DrawingAttributes;
        canvas.DrawingAttributes = tool with
        {
            Mode = InkCanvasNextMode.Shape,
            ShapeKind = kind,
            Stamp = StampAction.None,
            DrawingAttributes = pen
        };

        ShapeKeep = true;
    }

    /// <summary>
    /// 激光笔开关；开启时回到普通笔预设，关闭回到画笔
    /// </summary>
    public bool Laser
    {
        get => canvas.DrawingAttributes.Mode == InkCanvasNextMode.Laser;
        set => canvas.DrawingAttributes = canvas.DrawingAttributes with
        {
            Mode = value ? InkCanvasNextMode.Laser : InkCanvasNextMode.Ink,
            Stamp = StampAction.None,
            DrawingAttributes = value ? CreateLaser(pen) : pen
        };
    }

    public bool IsHighlighter => canvas.DrawingAttributes.DrawingAttributes.IsHighlighter;

    public Color Color => canvas.DrawingAttributes.DrawingAttributes.Color;

    public double Thickness => canvas.DrawingAttributes.DrawingAttributes.Width;

    /// <summary>
    /// 当前是否普通画笔：非荧光笔、非擦除/选择、无印章
    /// </summary>
    public bool IsPen => !IsHighlighter && !IsToolMode(Mode) && Stamp == StampAction.None;

    /// <summary>
    /// 选中笔画的共同颜色，混色或没有选区时为 null
    /// </summary>
    public Color? SelectedColor => Uniform(canvas.SelectedStrokes, stroke => stroke.DrawingAttributes.Color);

    /// <summary>
    /// 选中笔画的共同粗细，不一致或没有选区时为 null
    /// </summary>
    public double? SelectedThickness => Uniform(canvas.SelectedStrokes, stroke => stroke.DrawingAttributes.Width);

    /// <summary>
    /// 曲线拟合直接写在笔触属性上：例行笔与当前工具同步，下一笔生效
    /// </summary>
    public bool FitToCurve
    {
        get => pen.FitToCurve;
        set
        {
            pen.FitToCurve = value;

            var attributes = canvas.DrawingAttributes.DrawingAttributes;
            if (attributes.FitToCurve == value)
            {
                return;
            }

            attributes.FitToCurve = value;
            canvas.DrawingAttributes = canvas.DrawingAttributes with { DrawingAttributes = attributes };
        }
    }

    /// <summary>
    /// 换笔色：形状模式下点当前色回画笔，否则只换色并保留形状模式
    /// </summary>
    public void SetColor(Color color)
    {
        var tool = canvas.DrawingAttributes;

        if (IsShapeMode(tool.Mode) && color == pen.Color)
        {
            canvas.DrawingAttributes = tool with
            {
                Mode = InkCanvasNextMode.Ink,
                Stamp = StampAction.None,
                DrawingAttributes = pen
            };
            return;
        }

        // 退出荧光笔或激光笔时从普通笔预设起改，避免带上锁定预设的颜色与压感
        var attributes = tool.DrawingAttributes.IsHighlighter || tool.Mode == InkCanvasNextMode.Laser
            ? pen.Clone( )
            : tool.DrawingAttributes;
        attributes.Color = color;
        attributes.IsHighlighter = false;
        attributes.IgnorePressure = false;
        pen = attributes;

        canvas.DrawingAttributes = tool with
        {
            DrawingAttributes = attributes,
            Stamp = StampAction.None,
            Mode = IsToolMode(tool.Mode) ? InkCanvasNextMode.Ink : tool.Mode
        };
    }

    /// <summary>
    /// 换粗细，判定与换色一致
    /// </summary>
    public void SetThickness(double thickness)
    {
        var tool = canvas.DrawingAttributes;

        if (IsShapeMode(tool.Mode) && thickness == pen.Width)
        {
            canvas.DrawingAttributes = tool with
            {
                Mode = InkCanvasNextMode.Ink,
                Stamp = StampAction.None,
                DrawingAttributes = pen
            };
            return;
        }

        var attributes = tool.DrawingAttributes.IsHighlighter || tool.Mode == InkCanvasNextMode.Laser
            ? pen.Clone( )
            : tool.DrawingAttributes;
        attributes.Width = attributes.Height = thickness;
        attributes.IsHighlighter = false;
        attributes.IgnorePressure = false;
        pen = attributes;

        canvas.DrawingAttributes = tool with
        {
            DrawingAttributes = attributes,
            Stamp = StampAction.None,
            Mode = IsToolMode(tool.Mode) ? InkCanvasNextMode.Ink : tool.Mode
        };
    }

    /// <summary>
    /// 开关荧光笔；关掉时回到画笔预设
    /// </summary>
    public void SetHighlighter(bool on)
    {
        var attributes = on ? CreateHighlighter(pen) : pen;
        canvas.DrawingAttributes = canvas.DrawingAttributes with
        {
            DrawingAttributes = attributes,
            Mode = InkCanvasNextMode.Ink,
            Stamp = StampAction.None
        };
    }

    /// <summary>
    /// 选工具模式；点当前已激活的模式回画笔
    /// </summary>
    public void SetMode(InkCanvasNextMode mode)
    {
        var tool = canvas.DrawingAttributes;
        canvas.DrawingAttributes = tool with
        {
            Mode = tool.Mode == mode ? InkCanvasNextMode.Ink : mode,
            Stamp = StampAction.None,
            DrawingAttributes = pen
        };
    }

    /// <summary>
    /// 开关印章；克隆要求有选区，粘贴要求剪贴板有墨迹，前提不满足时不改动工具
    /// </summary>
    public void SetStamp(StampAction stamp, bool on)
    {
        if (!on)
        {
            if (canvas.DrawingAttributes.Stamp == stamp)
            {
                canvas.DrawingAttributes = canvas.DrawingAttributes with { Stamp = StampAction.None };
            }
            else
            {
                OnChanged( );
            }

            return;
        }

        var ready = stamp == StampAction.Clone
            ? canvas.HasSelection
            : Clipboard.ContainsData(StrokeCollection.InkSerializedFormat);

        if (!ready)
        {
            OnChanged( );
            return;
        }

        canvas.DrawingAttributes = canvas.DrawingAttributes with
        {
            DrawingAttributes = pen,
            Stamp = stamp,
            Mode = InkCanvasNextMode.Ink
        };
    }

    /// <summary>
    /// 清印章
    /// </summary>
    public void ClearStamp( )
    {
        canvas.DrawingAttributes = canvas.DrawingAttributes with { Stamp = StampAction.None };
    }

    /// <summary>
    /// 清屏：清印章、收回多指预览、清空墨迹
    /// </summary>
    public void Clear( )
    {
        ClearStamp( );
        canvas.ClearMultiTouchVisuals( );
        canvas.Laser.Clear( );
        canvas.Strokes.Clear( );
    }

    public void SetSelectedColor(Color color)
    {
        canvas.SetSelectedColor(color);
    }

    public void SetSelectedThickness(double thickness)
    {
        canvas.SetSelectedThickness(thickness);

        // 选区粗细从未知档位变成一致后要重新标出，宿主不会收到 SelectionChanged
        OnChanged( );
    }

    private static bool IsToolMode(InkCanvasNextMode mode)
    {
        return mode is InkCanvasNextMode.EraseStroke or InkCanvasNextMode.EraseArea or InkCanvasNextMode.Select or InkCanvasNextMode.Laser;
    }

    private static bool IsShapeMode(InkCanvasNextMode mode)
    {
        return mode == InkCanvasNextMode.Shape;
    }

    private static DrawingAttributes CreateHighlighter(DrawingAttributes source)
    {
        var attributes = source.Clone( );
        attributes.Color = HighlighterColor;
        attributes.Width = attributes.Height = HighlighterWidth;
        attributes.StylusTip = StylusTip.Ellipse;
        attributes.IgnorePressure = true;
        attributes.IsHighlighter = true;
        return attributes;
    }

    private static DrawingAttributes CreateLaser(DrawingAttributes source)
    {
        var attributes = source.Clone( );
        attributes.Color = LaserColor;
        attributes.StylusTip = StylusTip.Ellipse;
        attributes.IgnorePressure = true;
        attributes.IsHighlighter = false;
        attributes.FitToCurve = false;
        return attributes;
    }

    private static T? Uniform<T>(IReadOnlyList<Stroke> strokes, Func<Stroke, T> read)
        where T : struct
    {
        if (strokes.Count == 0)
        {
            return null;
        }

        var first = read(strokes[0]);
        return strokes.All(stroke => EqualityComparer<T>.Default.Equals(read(stroke), first)) ? first : null;
    }

    private void OnChanged( )
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
