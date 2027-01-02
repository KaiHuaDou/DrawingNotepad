using System;

using InkCanvasNext;

namespace LightBoard;

/// <summary>
/// settings.json 的内容：为 null 的项表示用户没设过，按程序默认值生效
/// </summary>
public record LightBoardSettings(
    bool? EdgeScrollHint = null,
    double? EdgeScrollTopThreshold = null,
    double? EdgeScrollBottomThreshold = null,
    double? EdgeScrollLeftThreshold = null,
    double? EdgeScrollRightThreshold = null,
    double? TouchDisplacementThreshold = null,
    double? PanZoomDisplaceThreshold = null,
    double? PinchLockDistance = null,
    bool? SmoothZoom = null,
    bool? MultiDrawFromDrawOnly = null,
    bool? FitToCurve = null,
    bool? Taper = null,
    int? TaperPoints = null,
    bool? ShapeDrawFocus = null,
    bool? ShapeDrawCenter = null,
    bool? ShapeDrawAsymptote = null,
    bool? ShapeDrawCylinderBaseCenter = null,
    bool? ShapeDrawConeBaseCenter = null,
    bool? ShapeCylinderDashed = null,
    bool? ShapeConeDashed = null,
    bool? ShapeCubeDashed = null,
    double? LaserLifetime = null,
    int? MaxHistoryCount = null,
    int? PalmEraseFingers = null,
    double? EraserDiameter = null,
    double? EraserPalmExtra = null,
    double? EraserMinLogicalDiameter = null,
    double? EraserRebuildThreshold = null,
    double? ToolbarScale = null,
    bool? ShowToolLabel = null,
    bool? ShowEraseStrokeButton = null,
    string? SwitchOutProcessName = null,
    SelectionDragMode? SelectionDragMode = null,
    bool? ToolAutoRevert = null,
    int? ToolAutoRevertCount = null,
    bool? ShowRevertCount = null,
    bool? PenUseDevicePressure = null,
    bool? PenHoverCursor = null,
    bool? PenBarrelErase = null,
    int? RecoveryIntervalSeconds = null,
    ExportFormat? LastExportFormat = null,
    int? LastExportScale = null,
    string? LastExportPath = null,
    bool? HideInkInScreenPassthrough = null,
    bool? HideInkInSlideShowPassthrough = null,
    bool? ScreenAnnotationDisableViewTransform = null,
    bool? SlideShowAnnotationDisableViewTransform = null,
    bool? CameraHighestFpsOnly = null,
    double? SimultaneousTouchGroupDistance = null,
    int? SimultaneousTouchGroupIgnorePositionMaxFingers = null,
    StartupSurface? StartupSurface = null,
    bool? RawInputEnabled = null
)
{
    public const double ToolbarScaleDefault = SettingsLimits.ToolbarScaleDefault;

    /// <summary>
    /// 按当前设置创建画布选项；未设置的项取程序默认值，越界值取边界
    /// </summary>
    public InkCanvasNextOptions CreateCanvasOptions( )
    {
        return new( )
        {
            PalmEraseFingers = EffectivePalmEraseFingers,
            TouchDisplacementThreshold = EffectiveTouchDisplacementThreshold,
            PanZoomDisplaceThreshold = EffectivePanZoomDisplaceThreshold,
            PinchLockDistance = EffectivePinchLockDistance,
            SmoothZoom = EffectiveSmoothZoom,
            MultiDrawFromDrawOnly = EffectiveMultiDrawFromDrawOnly,
            SimultaneousTouchGroupDistance = EffectiveSimultaneousTouchGroupDistance,
            SimultaneousTouchGroupIgnorePositionMaxFingers = EffectiveSimultaneousTouchGroupIgnorePositionMaxFingers,
            ShapeDrawFocus = EffectiveShapeDrawFocus,
            ShapeDrawCenter = EffectiveShapeDrawCenter,
            ShapeDrawAsymptote = EffectiveShapeDrawAsymptote,
            ShapeDrawCylinderBaseCenter = EffectiveShapeDrawCylinderBaseCenter,
            ShapeDrawConeBaseCenter = EffectiveShapeDrawConeBaseCenter,
            ShapeCylinderDashed = EffectiveShapeCylinderDashed,
            ShapeConeDashed = EffectiveShapeConeDashed,
            ShapeCubeDashed = EffectiveShapeCubeDashed,
            LaserLifetime = EffectiveLaserLifetime,
            Taper = new( ) { Enabled = EffectiveTaper, Points = EffectiveTaperPoints },
            EdgeScrollTopThreshold = EffectiveEdgeScrollHint ? EffectiveEdgeScrollTopThreshold : 0,
            EdgeScrollBottomThreshold = EffectiveEdgeScrollHint ? EffectiveEdgeScrollBottomThreshold : 0,
            EdgeScrollLeftThreshold = EffectiveEdgeScrollHint ? EffectiveEdgeScrollLeftThreshold : 0,
            EdgeScrollRightThreshold = EffectiveEdgeScrollHint ? EffectiveEdgeScrollRightThreshold : 0,
            MaxHistoryCount = EffectiveMaxHistoryCount,
            SelectionDragMode = EffectiveSelectionDragMode,
            Pen = new( )
            {
                UseDevicePressure = EffectivePenUseDevicePressure,
                HoverCursor = EffectivePenHoverCursor,
                BarrelErase = EffectivePenBarrelErase
            },
            Eraser = new( )
            {
                Diameter = EffectiveEraserDiameter,
                PalmExtra = EffectiveEraserPalmExtra,
                MinLogicalDiameter = EffectiveEraserMinLogicalDiameter,
                RebuildThreshold = EffectiveEraserRebuildThreshold
            }
        };
    }

    /// <summary>
    /// 按批注用途创建画布选项；批注可关闭手势变换视图
    /// </summary>
    public InkCanvasNextOptions CreateAnnotationCanvasOptions(AnnotationBarMode mode)
    {
        return CreateCanvasOptions( ) with
        {
            ViewTransformEnabled = !(mode == AnnotationBarMode.Screen
                ? EffectiveScreenAnnotationDisableViewTransform
                : EffectiveSlideShowAnnotationDisableViewTransform)
        };
    }

    internal bool EffectiveEdgeScrollHint => EdgeScrollHint ?? SettingsLimits.EdgeScrollHintDefault;

    internal double EffectiveEdgeScrollTopThreshold => EdgeScrollTopThreshold ?? InkCanvasNextOptions.EdgeScrollTopDefault;

    internal double EffectiveEdgeScrollBottomThreshold => EdgeScrollBottomThreshold ?? InkCanvasNextOptions.EdgeScrollBottomDefault;

    internal double EffectiveEdgeScrollLeftThreshold => EdgeScrollLeftThreshold ?? InkCanvasNextOptions.EdgeScrollLeftDefault;

    internal double EffectiveEdgeScrollRightThreshold => EdgeScrollRightThreshold ?? InkCanvasNextOptions.EdgeScrollRightDefault;

    internal double EffectiveTouchDisplacementThreshold => TouchDisplacementThreshold ?? InkCanvasNextOptions.TouchDisplacementThresholdDefault;

    internal double EffectivePanZoomDisplaceThreshold => PanZoomDisplaceThreshold ?? InkCanvasNextOptions.PanZoomDisplaceThresholdDefault;

    internal double EffectivePinchLockDistance => PinchLockDistance ?? InkCanvasNextOptions.PinchLockDistanceDefault;

    internal bool EffectiveSmoothZoom => SmoothZoom ?? InkCanvasNextOptions.SmoothZoomDefault;

    internal bool EffectiveMultiDrawFromDrawOnly => MultiDrawFromDrawOnly ?? InkCanvasNextOptions.MultiDrawFromDrawOnlyDefault;

    internal double EffectiveSimultaneousTouchGroupDistance
        => SimultaneousTouchGroupDistance is { } distance && double.IsFinite(distance) && distance > 0
            ? distance
            : new InkCanvasNextOptions( ).SimultaneousTouchGroupDistance;

    internal int EffectiveSimultaneousTouchGroupIgnorePositionMaxFingers
        => Math.Clamp(
            SimultaneousTouchGroupIgnorePositionMaxFingers
                ?? InkCanvasNextOptions.SimultaneousTouchGroupIgnorePositionMaxFingersDefault,
            InkCanvasNextOptions.SimultaneousTouchGroupIgnorePositionMaxFingersMin,
            InkCanvasNextOptions.SimultaneousTouchGroupIgnorePositionMaxFingersMax);

    internal bool EffectiveFitToCurve => FitToCurve ?? SettingsLimits.FitToCurveDefault;

    internal bool EffectiveTaper => Taper ?? TaperParameters.EnabledDefault;

    internal int EffectiveTaperPoints => TaperPoints ?? TaperParameters.PointsDefault;

    internal bool EffectiveShapeDrawFocus => ShapeDrawFocus ?? InkCanvasNextOptions.ShapeDrawFocusDefault;

    internal bool EffectiveShapeDrawCenter => ShapeDrawCenter ?? InkCanvasNextOptions.ShapeDrawCenterDefault;

    internal bool EffectiveShapeDrawAsymptote => ShapeDrawAsymptote ?? InkCanvasNextOptions.ShapeDrawAsymptoteDefault;

    internal bool EffectiveShapeDrawCylinderBaseCenter
        => ShapeDrawCylinderBaseCenter ?? InkCanvasNextOptions.ShapeDrawCylinderBaseCenterDefault;

    internal bool EffectiveShapeDrawConeBaseCenter
        => ShapeDrawConeBaseCenter ?? InkCanvasNextOptions.ShapeDrawConeBaseCenterDefault;

    internal bool EffectiveShapeCylinderDashed => ShapeCylinderDashed ?? InkCanvasNextOptions.ShapeCylinderDashedDefault;

    internal bool EffectiveShapeConeDashed => ShapeConeDashed ?? InkCanvasNextOptions.ShapeConeDashedDefault;

    internal bool EffectiveShapeCubeDashed => ShapeCubeDashed ?? InkCanvasNextOptions.ShapeCubeDashedDefault;

    internal double EffectiveLaserLifetime => LaserLifetime is { } value && double.IsFinite(value)
        ? Math.Clamp(value, InkCanvasNextOptions.LaserLifetimeMin, InkCanvasNextOptions.LaserLifetimeMax)
        : InkCanvasNextOptions.LaserLifetimeDefault;

    internal int EffectiveMaxHistoryCount => MaxHistoryCount ?? InkCanvasNextOptions.MaxHistoryCountDefault;

    internal int EffectivePalmEraseFingers
        => Math.Clamp(PalmEraseFingers ?? InkCanvasNextOptions.PalmEraseFingersDefault, InkCanvasNextOptions.PalmEraseFingersMin, InkCanvasNextOptions.PalmEraseFingersMax);

    internal double EffectiveEraserDiameter => EraserDiameter ?? EraserParameters.DiameterDefault;

    internal double EffectiveEraserPalmExtra => EraserPalmExtra ?? EraserParameters.PalmExtraDefault;

    internal double EffectiveEraserMinLogicalDiameter => EraserMinLogicalDiameter ?? EraserParameters.MinLogicalDiameterDefault;

    internal double EffectiveEraserRebuildThreshold => EraserRebuildThreshold ?? EraserParameters.RebuildThresholdDefault;

    internal double EffectiveToolbarScale => Math.Clamp(ToolbarScale ?? SettingsLimits.ToolbarScaleDefault, SettingsLimits.ToolbarScaleMin, SettingsLimits.ToolbarScaleMax);

    internal bool EffectiveShowToolLabel => ShowToolLabel ?? SettingsLimits.ShowToolLabelDefault;

    internal bool EffectiveShowEraseStrokeButton => ShowEraseStrokeButton ?? SettingsLimits.ShowEraseStrokeButtonDefault;

    internal string EffectiveSwitchOutProcess
        => string.IsNullOrWhiteSpace(SwitchOutProcessName) ? SettingsLimits.SwitchOutProcessDefault : SwitchOutProcessName.Trim( );

    internal SelectionDragMode EffectiveSelectionDragMode
        => SelectionDragMode is { } mode && Enum.IsDefined(mode) ? mode : InkCanvasNextOptions.SelectionDragModeDefault;

    internal bool EffectiveToolAutoRevert => ToolAutoRevert ?? SettingsLimits.ToolAutoRevertDefault;

    internal int EffectiveToolAutoRevertCount
        => Math.Clamp(ToolAutoRevertCount ?? SettingsLimits.ToolAutoRevertCountDefault, SettingsLimits.ToolAutoRevertCountMin, SettingsLimits.ToolAutoRevertCountMax);

    internal bool EffectiveShowRevertCount => ShowRevertCount ?? SettingsLimits.ShowRevertCountDefault;

    internal bool EffectivePenUseDevicePressure => PenUseDevicePressure ?? PenParameters.UseDevicePressureDefault;

    internal bool EffectivePenHoverCursor => PenHoverCursor ?? PenParameters.HoverCursorDefault;

    internal bool EffectivePenBarrelErase => PenBarrelErase ?? PenParameters.BarrelEraseDefault;

    internal bool EffectiveRawInputEnabled => RawInputEnabled ?? true;

    internal TimeSpan EffectiveRecoveryInterval
        => TimeSpan.FromSeconds(Math.Clamp(RecoveryIntervalSeconds ?? SettingsLimits.RecoveryIntervalDefault, SettingsLimits.RecoveryIntervalMin, SettingsLimits.RecoveryIntervalMax));

    internal ExportFormat EffectiveExportFormat
        => LastExportFormat is { } value && Enum.IsDefined(value) ? value : ExportFormat.Png;

    internal int EffectiveExportScale
        => LastExportScale is { } value && Array.IndexOf(SettingsLimits.ExportScales, value) >= 0
            ? value
            : SettingsLimits.ExportScaleDefault;

    internal string EffectiveExportPath
        => string.IsNullOrWhiteSpace(LastExportPath) ? string.Empty : LastExportPath.Trim( );

    internal bool EffectiveHideInkInScreenPassthrough
        => HideInkInScreenPassthrough ?? SettingsLimits.PassthroughHideInkDefault;

    internal bool EffectiveHideInkInSlideShowPassthrough
        => HideInkInSlideShowPassthrough ?? SettingsLimits.PassthroughHideInkDefault;

    internal bool EffectiveScreenAnnotationDisableViewTransform
        => ScreenAnnotationDisableViewTransform ?? SettingsLimits.AnnotationDisableViewTransformDefault;

    internal bool EffectiveSlideShowAnnotationDisableViewTransform
        => SlideShowAnnotationDisableViewTransform ?? SettingsLimits.AnnotationDisableViewTransformDefault;

    internal bool EffectiveCameraHighestFpsOnly
        => CameraHighestFpsOnly ?? SettingsLimits.CameraHighestFpsOnlyDefault;

    internal StartupSurface EffectiveStartupSurface
        => StartupSurface is { } surface && Enum.IsDefined(surface) ? surface : SettingsLimits.StartupSurfaceDefault;
}

/// <summary>
/// 应用层设置项的范围，设置窗口与消费点共用；
/// 画布参数的范围由 InkCanvasNextOptions 与 EraserParameters 的常数给出
/// </summary>
internal static class SettingsLimits
{
    public const bool EdgeScrollHintDefault = true;
    public const bool FitToCurveDefault = true;
    public const double ToolbarScaleDefault = 1;
    public const double ToolbarScaleMin = 0.75;
    public const double ToolbarScaleMax = 1.5;
    public const bool ShowToolLabelDefault = true;
    public const bool ShowEraseStrokeButtonDefault = true;
    public const bool ToolAutoRevertDefault = false;
    public const int ToolAutoRevertCountDefault = 1;
    public const int ToolAutoRevertCountMin = 1;
    public const int ToolAutoRevertCountMax = 10;
    public const bool ShowRevertCountDefault = true;
    public const int RecoveryIntervalDefault = 60;
    public const int RecoveryIntervalMin = 10;
    public const int RecoveryIntervalMax = 600;
    public const int ExportScaleDefault = 100;
    public static readonly int[] ExportScales = [25, 50, 100];
    public const bool PassthroughHideInkDefault = true;
    public const bool AnnotationDisableViewTransformDefault = false;
    public const bool CameraHighestFpsOnlyDefault = false;
    public const StartupSurface StartupSurfaceDefault = StartupSurface.Board;
#if DEBUG
    public const string SwitchOutProcessDefault = "thorium";
#else
    public const string SwitchOutProcessDefault = "msedge";
#endif
}
